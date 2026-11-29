"""Verify isolated fixed-compiler AccessKit inputs before executing the build."""
import argparse
import hashlib
import json
from pathlib import Path
import tarfile


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def isolated(workspace, relative):
    path = (workspace / relative).resolve()
    if not path.is_relative_to((workspace / ".godot").resolve()):
        raise ValueError("AccessKit build input escapes ignored workspace")
    return path


def check_members(archive, directory, component=None, exclude=None):
    expected = set()
    with tarfile.open(archive) as contents:
        for member in contents.getmembers():
            if not member.isfile():
                continue
            parts = Path(member.name).parts
            if component:
                if len(parts) < 3 or parts[1] != component or parts[2] not in ("bin", "lib"):
                    continue
                relative = Path(*parts[2:])
            else:
                relative = Path(*parts[1:])
            if relative.is_absolute() or ".." in relative.parts:
                raise ValueError("Archive path escapes destination")
            path = directory / relative
            if path.is_symlink() or not path.is_file() or path.read_bytes() != contents.extractfile(member).read():
                raise ValueError(f"Extracted source/tool input mismatch: {relative}")
            expected.add(relative.as_posix())
    if not expected:
        raise ValueError("Archive has no selected input members")
    if exclude is not None:
        actual = {path.relative_to(directory).as_posix() for path in directory.rglob("*")
                  if path.is_file() and path.relative_to(directory).parts[0] not in exclude}
        if actual != expected:
            raise ValueError("Unreviewed extracted source files")
    return len(expected)


def verify(workspace, manifest_path):
    data = json.loads(manifest_path.read_text(encoding="utf-8"))
    base = isolated(workspace, data["buildDirectory"])
    source = base / "source"
    if sha(base / "channel.toml") != data["channelSha256"]:
        raise ValueError("Compiler release manifest mismatch")
    for item in data["archives"]:
        archive = base / item["file"]
        if sha(archive) != item["sha256"]:
            raise ValueError("AccessKit archive checksum mismatch")
        check_members(archive, source if item["component"] == "source" else base / "toolchain",
                      None if item["component"] == "source" else item["component"],
                      ("target",) if item["component"] == "source" else None)
    tool_files = set()
    for item in data["archives"]:
        if item["component"] == "source":
            continue
        with tarfile.open(base / item["file"]) as contents:
            for member in contents.getmembers():
                parts = Path(member.name).parts
                if member.isfile() and len(parts) >= 3 and parts[1] == item["component"] and parts[2] in ("bin", "lib"):
                    tool_files.add(Path(*parts[2:]).as_posix())
    actual_tools = {path.relative_to(base / "toolchain").as_posix()
                    for path in (base / "toolchain").rglob("*") if path.is_file()}
    if actual_tools != tool_files:
        raise ValueError("Unreviewed compiler toolchain files")
    reviewed = json.loads((workspace / "packaging/engine-build/accesskit-review.json").read_text(encoding="utf-8"))
    if sha(source / "Cargo.lock") != reviewed["lockSha256"] or sha(source / "Cargo.toml") != reviewed["rootMetadataSha256"]:
        raise ValueError("AccessKit publisher metadata mismatch")
    # Cargo downloads only selected packages; verify both cache archives and consumed source.
    registry = base / "cargo-home/registry"
    for item in reviewed["components"]:
        name = f'{item["name"]}-{item["version"]}'
        archives = list((registry / "cache").glob(f"*/{name}.crate"))
        directories = list((registry / "src").glob(f"*/{name}"))
        if len(archives) != 1 or len(directories) != 1 or sha(archives[0]) != item["archiveSha256"]:
            raise ValueError("Selected Cargo dependency input mismatch")
        check_members(archives[0], directories[0], exclude=(".cargo-ok", ".cargo-checksum.json"))
    return {"selectedCrates": len(reviewed["components"]), "rustVersion": data["rustVersion"]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--manifest", type=Path, required=True)
    args = parser.parse_args()
    print("ACCESSKIT_BUILD_INPUTS_PASS", json.dumps(verify(args.workspace, args.manifest)))


if __name__ == "__main__":
    main()
