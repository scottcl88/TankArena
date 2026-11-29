"""Verify conservative ANGLE header legal coverage without executing source."""
import argparse
import hashlib
import json
from pathlib import Path
from extract_native_legal import comments
from verify_angle_source_review import archive_files
from verify_angle_review import checked_path, verify_hash


def verify(workspace, evidence=False):
    record = json.loads((workspace / "packaging/engine-build/angle-header-attributions.json").read_bytes())
    if len(record["files"]) != 1179 or len({x["path"] for x in record["files"]}) != 1179:
        raise ValueError("ANGLE header coverage differs")
    blocks = {x["sha256"]: x["text"] for x in record["legalComments"]}
    for key, text in blocks.items():
        if hashlib.sha256(text.encode()).hexdigest() != key:
            raise ValueError("ANGLE header attribution hash differs")
    source = None
    if evidence:
        item = record["sourceArchive"]
        path = checked_path(workspace / ".godot/engine-build/linkage-review", item["evidenceFile"])
        verify_hash(path, item["sha256"])
        source = archive_files(path, "angle-" + record["angleRevision"])
    for item in record["files"]:
        if any(x["sha256"] not in blocks for x in item["legalComments"]):
            raise ValueError("Missing ANGLE header attribution")
        if source is not None:
            data = source[item["path"]]
            actual = [{k: x[k] for k in ("offset", "bytes", "sha256")} for x in comments(data)]
            if hashlib.sha256(data).hexdigest() != item["sha256"] or actual != item["legalComments"]:
                raise ValueError("ANGLE header source association differs")
    return {"headers": 1179, "comments": len(blocks), "evidence": evidence}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", action="store_true")
    args = parser.parse_args()
    print("ANGLE_HEADER_REVIEW_PASS", json.dumps(verify(args.workspace, args.evidence)))
