"""Check fixed-runtime notice and verified compiler archive identities."""
import argparse
import hashlib
import json
from pathlib import Path
import tarfile
from verify_rust_runtime_review import checked_path, verify_hash
from compare_rust_archive_objects import compare


def verify(workspace, evidence=False):
    record = json.loads((workspace / "packaging/engine-build/fixed-runtime-review.json").read_bytes())
    if record["rustVersion"] != "1.97.1" or len(record["noticeFiles"]) != 9:
        raise ValueError("Fixed runtime inventory differs")
    for item in record["noticeFiles"]:
        verify_hash(checked_path(workspace, item["path"]), item["sha256"])
    if evidence:
        folder = workspace / ".godot/engine-build/accesskit-fixed"
        for item in record["archives"]:
            verify_hash(checked_path(folder, item["file"]), item["sha256"])
        with tarfile.open(folder / "rustc.tar.xz") as archive:
            for item in record["noticeFiles"]:
                if "archiveMember" in item and archive.extractfile(item["archiveMember"]).read() != (workspace / item["path"]).read_bytes():
                    raise ValueError("Fixed runtime upstream notice differs")
        comparison = json.loads((folder / "rust-archive-comparison.json").read_bytes())
        if comparison["librarySha256"] != record["librarySha256"] or comparison["rlibs"] != record["objectEvidence"]:
            raise ValueError("Fixed runtime member evidence differs")
        library = folder / "source/target/x86_64-pc-windows-msvc/release/accesskit.lib"
        verify_hash(library, record["librarySha256"])
    return {"notices": 9, "rust": "1.97.1", "evidence": evidence}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", action="store_true")
    args = parser.parse_args()
    print("FIXED_RUNTIME_REVIEW_PASS", json.dumps(verify(args.workspace, args.evidence)))
