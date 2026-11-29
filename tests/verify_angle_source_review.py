"""Verify ANGLE compiled-file legal evidence without executing upstream sources."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import tarfile

from compare_rust_archive_objects import members
from verify_angle_review import checked_path, verify_hash


def legal_comments(data):
    """Retain complete legal comments, including non-leading generator exceptions."""
    pattern = rb"/\*.*?\*/|(?m:^[ \t]*//[^\r\n]*(?:\r?\n[ \t]*//[^\r\n]*)*)"
    results = []
    for match in re.finditer(pattern, data, re.S):
        text = match.group()
        if not re.search(rb"copyright|As a special exception", text, re.I):
            continue
        start = match.start()
        if text.lstrip().startswith(b"//"):
            lines = text.splitlines(keepends=True)
            first = next(i for i, line in enumerate(lines) if b"copyright" in line.lower())
            start += sum(map(len, lines[:first]))
            lines = lines[first:]
            end = next((i + 1 for i, line in enumerate(lines) if b"LICENSE file." in line), len(lines))
            text = b"".join(lines[:end]).rstrip(b"\r\n")
        results.append({"offset": start, "bytes": len(text), "sha256": hashlib.sha256(text).hexdigest(),
                        "text": text.decode("utf-8")})
    return results


def archive_files(path, expected_root):
    result = {}
    with tarfile.open(path) as archive:
        for item in archive.getmembers():
            parts = PurePosixPath(item.name).parts
            if not parts or parts[0] != expected_root or ".." in parts or item.name.startswith("/"):
                raise ValueError("Unexpected source archive path")
            if item.isfile():
                name = "/".join(parts[1:])
                if name in result:
                    raise ValueError("Duplicate source archive member")
                result[name] = archive.extractfile(item).read()
            elif not item.isdir():
                raise ValueError("Unexpected source archive link/type")
    return result


def verify(workspace, evidence=None, libraries=False):
    manifest = json.loads((workspace / "packaging/engine-build/angle-review.json").read_text(encoding="utf-8"))
    record = manifest["sourceReview"]
    coverage = json.loads(verify_hash(checked_path(workspace, record["path"]), record["sha256"]))
    if len(coverage["translationUnits"]) != record["translationUnits"]:
        raise ValueError("Compiled source coverage count differs")
    blocks = {item["sha256"]: item for item in coverage["legalComments"]}
    if len(blocks) != len(coverage["legalComments"]):
        raise ValueError("Duplicate legal comment")
    for item in blocks.values():
        data = item["text"].encode("utf-8")
        if hashlib.sha256(data).hexdigest() != item["sha256"]:
            raise ValueError("Legal comment hash mismatch")
        if not re.fullmatch(rb"/\*.*?\*/|(?m:^[ \t]*//[^\r\n]*(?:\r?\n[ \t]*//[^\r\n]*)*)", data, re.S):
            raise ValueError("Expected only a legal comment")
    sources = None
    wrapper = None
    if evidence:
        verify_hash(checked_path(evidence, record["sourceArchive"]["evidenceFile"]), record["sourceArchive"]["sha256"])
        sources = archive_files(checked_path(evidence, record["sourceArchive"]["evidenceFile"]),
                                "angle-" + manifest["angleRevision"])
        verify_hash(checked_path(evidence, record["wrapperArchive"]["evidenceFile"]), record["wrapperArchive"]["sha256"])
        wrapper = archive_files(checked_path(evidence, record["wrapperArchive"]["evidenceFile"]),
                                "godot-angle-static-" + manifest["wrapperRevision"])
        for item in coverage["wrapperPatches"]:
            data = wrapper[item["path"]]
            if hashlib.sha256(data).hexdigest() != item["sha256"]:
                raise ValueError("Wrapper patch provenance differs")
    seen = set()
    for item in coverage["translationUnits"]:
        identity = item["library"], item["member"]
        if identity in seen or not item["legalComments"]:
            raise ValueError("Missing/duplicate compiled-file attribution")
        seen.add(identity)
        for comment in item["legalComments"]:
            if comment["sha256"] not in blocks:
                raise ValueError("Missing legal comment association")
        if sources is not None:
            data = sources[item["sourcePath"]]
            if hashlib.sha256(data).hexdigest() != item["sourceSha256"]:
                raise ValueError("Compiled source provenance differs")
            actual = [{key: block[key] for key in ("offset", "bytes", "sha256")} for block in legal_comments(data)]
            if actual != item["legalComments"]:
                raise ValueError("Source legal comment coverage differs")
    if libraries:
        actual = set()
        by_member = {(item["library"], item["member"]): item for item in coverage["translationUnits"]}
        for item in manifest["libraries"]:
            data = verify_hash(checked_path(workspace, item["path"]), item["sha256"])
            for name, payload in members(data):
                if name.startswith("angle\\"):
                    actual.add((item["path"], name))
                    entry = by_member.get((item["path"], name))
                    if entry is None or hashlib.sha256(payload).hexdigest() != entry["objectSha256"]:
                        raise ValueError("Compiled source/object evidence differs")
        if seen != actual:
            raise ValueError("Compiled source/archive coverage differs")
    return {"translationUnits": len(seen), "legalComments": len(blocks), "distributionReview": "pending"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", type=Path)
    parser.add_argument("--libraries", action="store_true")
    args = parser.parse_args()
    print("ANGLE_SOURCE_REVIEW_PASS", json.dumps(verify(args.workspace, args.evidence, args.libraries)))


if __name__ == "__main__":
    main()
