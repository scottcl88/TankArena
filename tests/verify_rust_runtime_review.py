"""Check retained Rust runtime evidence without granting distribution clearance."""
import argparse
import hashlib
import json
from pathlib import Path

from compare_rust_archive_objects import compare


def checked_path(root, relative):
    path = Path(relative)
    if path.is_absolute() or ".." in path.parts:
        raise ValueError("Review path escapes workspace")
    return root / path


def verify_hash(path, expected):
    if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
        raise ValueError(f"Review hash mismatch: {path}")


def verify(workspace, evidence=None, library=None):
    manifest = json.loads((workspace / "packaging/engine-build/rust-runtime-review.json").read_text(encoding="utf-8"))
    if manifest["schemaVersion"] != 1 or not manifest["remaining"]:
        raise ValueError("Expected partial review and remaining gates")
    paths = set()
    for item in manifest["noticeFiles"]:
        if item["path"] in paths:
            raise ValueError("Duplicate notice association")
        paths.add(item["path"])
        verify_hash(checked_path(workspace, item["path"]), item["sha256"])
    if evidence:
        verify_hash(evidence / "sources/rust-channel-1.97.0.toml", manifest["channelManifest"]["sha256"])
        for item in manifest["archives"]:
            verify_hash(checked_path(evidence, item["file"]), item["sha256"])
        for item in manifest["advisorySnapshots"]:
            path = checked_path(evidence, f'advisories/rust-std-{item["name"]}.json')
            verify_hash(path, item["sha256"])
            if len(json.loads(path.read_text(encoding="utf-8"))) != item["matchingEntries"]:
                raise ValueError("Advisory count differs")
        if library:
            verify_hash(library, manifest["staticLibrarySha256"])
            actual = compare(library, evidence / "rust-std-extracted")
            expected = {item["rlib"]: item for item in manifest["objectEvidence"]}
            if set(expected) != {item["rlib"] for item in actual["rlibs"]}:
                raise ValueError("Runtime match set differs")
            for item in actual["rlibs"]:
                for key in ("rlibSha256", "objectMatches", "otherMatches"):
                    if item[key] != expected[item["rlib"]][key]:
                        raise ValueError("Runtime object evidence differs")
                for sample in expected[item["rlib"]]["samples"]:
                    if sample not in item["matches"]:
                        raise ValueError("Runtime sample differs")
    elif library:
        raise ValueError("Library comparison requires evidence directory")
    return {"notices": len(paths), "compilerFinding": manifest["compilerFinding"]["status"],
            "distributionReview": "pending"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", type=Path)
    parser.add_argument("--library", type=Path)
    args = parser.parse_args()
    print("RUST_RUNTIME_REVIEW_INTEGRITY_PASS", json.dumps(verify(args.workspace, args.evidence, args.library)))


if __name__ == "__main__":
    main()
