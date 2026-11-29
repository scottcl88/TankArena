"""Check partial ANGLE notice/source/object evidence; no distribution clearance."""
import argparse
import hashlib
import json
from pathlib import Path
import re

from compare_rust_archive_objects import members


def checked_path(root, relative):
    path = Path(relative)
    if path.is_absolute() or ".." in path.parts or path.drive:
        raise ValueError("Review path escapes workspace")
    resolved = (root / path).resolve()
    if not resolved.is_relative_to(root.resolve()):
        raise ValueError("Review path escapes workspace")
    return resolved


def digest(data):
    return hashlib.sha256(data).hexdigest()


def verify_hash(path, expected):
    data = path.read_bytes()
    if digest(data) != expected:
        raise ValueError(f"Review hash mismatch: {path}")
    return data


def verify(workspace, evidence=None, libraries=False):
    manifest = json.loads((workspace / "packaging/engine-build/angle-review.json").read_text(encoding="utf-8"))
    if manifest["schemaVersion"] != 1 or not manifest["remaining"]:
        raise ValueError("Expected partial review and remaining gates")
    notice_names = set()
    source_files = None
    for item in manifest["noticeFiles"]:
        name = Path(item["path"]).name
        if name in notice_names:
            raise ValueError("Duplicate notice association")
        notice_names.add(name)
        data = verify_hash(checked_path(workspace, item["path"]), item["sha256"])
        if evidence:
            if "sourceArchiveMember" in item:
                from verify_angle_source_review import archive_files, legal_comments
                if source_files is None:
                    record = manifest["sourceReview"]["sourceArchive"]
                    verify_hash(checked_path(evidence, record["evidenceFile"]), record["sha256"])
                    source_files = archive_files(checked_path(evidence, record["evidenceFile"]),
                                                 "angle-" + manifest["angleRevision"])
                source = source_files[item["sourceArchiveMember"]]
                if item["retention"].startswith("exact legal comment blocks"):
                    source = b"\n\n".join(block["text"].encode("utf-8") for block in legal_comments(source)
                                           if "Free Software Foundation" in block["text"])
            else:
                source = checked_path(evidence, item["evidenceFile"]).read_bytes()
            if "byteLength" in item:
                start = item["byteOffset"]
                source = source[start:start + item["byteLength"]]
            if source != data:
                raise ValueError("Upstream notice bytes differ")
    for component in manifest["components"]:
        if not component["notices"] or not set(component["notices"]) <= notice_names:
            raise ValueError("Missing component notice")
    record = manifest["attributions"]
    data = verify_hash(checked_path(workspace, record["path"]), record["sha256"])
    attributions = json.loads(data)
    if len(attributions["headers"]) != record["legalHeaders"] or len(attributions["examinedWithoutLegalHeader"]) != record["generatedHeadersExamined"]:
        raise ValueError("Attribution count differs")
    paths = set()
    for item in attributions["headers"] + attributions["examinedWithoutLegalHeader"]:
        identity = item["component"], item["sourcePath"]
        if identity in paths:
            raise ValueError("Duplicate source attribution")
        paths.add(identity)
        if not item["notices"] or not set(item["notices"]) <= notice_names:
            raise ValueError("Missing attribution notice")
        if "header" in item:
            header = item["header"].encode("utf-8")
            if digest(header) != item["headerSha256"] or len(header) != item["byteLength"]:
                raise ValueError("Legal header bytes differ")
            if not re.fullmatch(rb"\s*/\*.*?\*/", header, re.S) or b"Copyright" not in header:
                raise ValueError("Expected only a leading legal comment")
        if evidence:
            source = verify_hash(checked_path(evidence, item["evidenceFile"]), item["sourceSha256"])
            if "header" in item:
                start = item["byteOffset"]
                if source[start:start + item["byteLength"]] != header:
                    raise ValueError("Upstream legal header bytes differ")
    zlib_sources = {item["sourcePath"] for item in attributions["headers"]
                    if item["component"] == "chromium-zlib" and item["selectedTranslationUnit"]}
    if zlib_sources != set(manifest["selectedZlibSources"]) or len(zlib_sources) != 18:
        raise ValueError("Selected zlib attribution coverage differs")
    expected_members = {"third_party\\zlib\\" + str(Path(path).with_suffix("")).replace("/", "\\")
                        + ".windows.x86_64.obj" for path in zlib_sources}
    expected_members.add("angle\\src\\common\\third_party\\xxhash\\xxhash.windows.x86_64.obj")
    object_members = [item["member"] for item in manifest["objectEvidence"]]
    if len(object_members) != len(expected_members) or set(object_members) != expected_members:
        raise ValueError("Selected source/object associations differ")
    if evidence:
        folder = evidence / "angle-legal"
        for name, revision in (("angle", manifest["angleRevision"]), ("third_party-zlib", manifest["zlibRevision"])):
            metadata = json.loads((folder / f"wrapper-{name}.json").read_text(encoding="utf-8"))
            if metadata["sha"] != revision or f'ref={manifest["wrapperRevision"]}' not in metadata["url"]:
                raise ValueError("Wrapper submodule provenance differs")
        for item in manifest["wrapperFiles"]:
            verify_hash(folder / ("wrapper-" + item["file"]), item["sha256"])
        selected = re.findall(r'"third_party/zlib/([^"\n]+\.(?:c|cc))"',
                              (folder / "wrapper-SConstruct").read_text(encoding="utf-8"))
        if selected != manifest["selectedZlibSources"]:
            raise ValueError("Wrapper source selection differs")
        version = re.search(rb'#define ZLIB_VERSION "([^"]+)"', (folder / "zlib-zlib.h").read_bytes())
        if not version or version.group(1).decode("ascii") != manifest["zlibVersion"]:
            raise ValueError("Fork version differs")
    if libraries:
        verify_hash(checked_path(workspace, manifest["archive"]["path"]), manifest["archive"]["sha256"])
        actual = []
        for item in manifest["libraries"]:
            data = verify_hash(checked_path(workspace, item["path"]), item["sha256"])
            objects = list(members(data))
            if len(objects) != item["archiveMembers"]:
                raise ValueError("Static archive member count differs")
            for name, payload in objects:
                if name.startswith("third_party\\zlib\\") or "third_party\\xxhash\\" in name:
                    actual.append({"library": item["path"], "member": name,
                                   "sha256": digest(payload), "bytes": len(payload)})
        if actual != manifest["objectEvidence"]:
            raise ValueError("Static object evidence differs")
    return {"notices": len(notice_names), "legalHeaders": record["legalHeaders"],
            "zlibTranslationUnits": len(zlib_sources), "distributionReview": "pending"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", type=Path)
    parser.add_argument("--libraries", action="store_true")
    args = parser.parse_args()
    print("ANGLE_REVIEW_INTEGRITY_PASS", json.dumps(verify(args.workspace, args.evidence, args.libraries)))


if __name__ == "__main__":
    main()
