"""Verify exact isolated ANGLE backport inputs and single-member substitution."""
import argparse
import hashlib
import json
from pathlib import Path

from compare_rust_archive_objects import members
from verify_angle_review import checked_path, verify_hash
from verify_angle_source_review import archive_files


def verify_members(old, new, object_bytes):
    member = "angle\\src\\compiler\\translator\\ParseContext.windows.x86_64.obj"
    if len(old) != 372 or set(old) != set(new) or [key for key in old if old[key] != new[key]] != [member]:
        raise ValueError("Expected exactly one changed ANGLE member")
    if new[member] != object_bytes:
        raise ValueError("Rebuilt member differs from archive")
    return member


def verify(workspace, build=False):
    manifest = json.loads((workspace / "packaging/engine-build/angle-review.json").read_bytes())
    patch = json.loads((workspace / "packaging/engine-patches/angle-sampler-order.json").read_bytes())
    root = workspace / ".godot/engine-build/angle-fixed"
    if patch["angleRevision"] != manifest["angleRevision"] or patch["license"] != "BSD-3-Clause":
        raise ValueError("Unreviewed sampler source/license")
    for path_key, hash_key in (("patchPath", "patchSha256"), ("upstreamPatchPath", "upstreamPatchSha256"), ("licensePath", "licenseSha256")):
        verify_hash(checked_path(workspace, patch[path_key]), patch[hash_key])
    source_record = manifest["sourceReview"]
    evidence = workspace / ".godot/engine-build/linkage-review"
    for key, prefix, destination in (("sourceArchive", "angle-", root / "angle"),
                                      ("wrapperArchive", "godot-angle-static-", root)):
        item = source_record[key]
        archive = checked_path(evidence, item["evidenceFile"])
        verify_hash(archive, item["sha256"])
        originals = archive_files(archive, prefix + item["revision"])
        for name, data in originals.items():
            expected = hashlib.sha256(data).hexdigest()
            if key == "sourceArchive" and name == patch["sourceFile"]:
                if expected != patch["baselineSha256"]:
                    raise ValueError("Sampler baseline differs")
                expected = patch["patchedSha256"]
            verify_hash(checked_path(destination, name), expected)
    if (root / "custom.py").exists():
        raise ValueError("Unreviewed ANGLE build defaults")
    if build:
        old_path = workspace / manifest["libraries"][0]["path"]
        verify_hash(old_path, manifest["libraries"][0]["sha256"])
        new_path = root / "bin/libANGLE.windows.x86_64.lib"
        old, new = dict(members(old_path.read_bytes())), dict(members(new_path.read_bytes()))
        member = "angle\\src\\compiler\\translator\\ParseContext.windows.x86_64.obj"
        object_path = root / member.replace("\\", "/")
        verify_members(old, new, object_path.read_bytes())
        return {"members": len(new), "changedMember": member,
                "objectSha256": hashlib.sha256(new[member]).hexdigest(),
                "librarySha256": hashlib.sha256(new_path.read_bytes()).hexdigest()}
    return {"inputs": "verified"}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--build", action="store_true")
    args = parser.parse_args()
    print("ANGLE_SAMPLER_BUILD_PASS", json.dumps(verify(args.workspace, args.build)))
