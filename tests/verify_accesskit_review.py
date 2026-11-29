"""Verify retained AccessKit review evidence; never grant distribution clearance."""
import argparse
import hashlib
import json
from pathlib import Path
import tomllib


def verify_hash(path, expected):
    if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
        raise ValueError(f"Review evidence hash mismatch: {path}")


def verify(workspace, evidence=None):
    manifest = json.loads((workspace / "packaging/engine-build/accesskit-review.json").read_text(encoding="utf-8"))
    if manifest["schemaVersion"] != 1 or not manifest["remaining"]:
        raise ValueError("Expected a partial review with explicit remaining gates")
    notices = {}
    for item in manifest["noticeFiles"]:
        relative = Path(item["path"])
        if relative.is_absolute() or ".." in relative.parts:
            raise ValueError("Notice path escapes the workspace")
        verify_hash(workspace / relative, item["sha256"])
        if item["path"] in notices:
            raise ValueError("Duplicate notice path")
        notices[item["path"]] = item
    for component in manifest["components"]:
        if not component["notices"] or any(path not in notices for path in component["notices"]):
            raise ValueError("Missing component notice association")
        if not component["archiveVerified"] and not component.get("reviewLimit"):
            raise ValueError("Unavailable archive lacks a limitation record")
    attribution = manifest["attributionRecord"]
    verify_hash(workspace / attribution["path"], attribution["sha256"])
    headers = json.loads((workspace / attribution["path"]).read_text(encoding="utf-8"))
    if len(headers) != attribution["headers"]:
        raise ValueError("Attribution header count differs")
    for header in headers:
        if any(line.strip() and not line.strip().startswith("//") for line in header["header"].splitlines()):
            raise ValueError("Attribution record contains non-comment source")
        if evidence:
            verify_hash(evidence / "accesskit-crates" / header["archive"], header["archiveSha256"])
    if evidence:
        verify_hash(evidence / "sources/accesskit-Cargo.lock", manifest["lockSha256"])
        verify_hash(evidence / "sources/accesskit-Cargo.toml", manifest["rootMetadataSha256"])
        lock = tomllib.loads((evidence / "sources/accesskit-Cargo.lock").read_text(encoding="utf-8"))
        packages = {}
        for package in lock["package"]:
            packages.setdefault(package["name"], []).append(package)
        pending, closure = ["accesskit", "accesskit_windows"], set()
        while pending:
            name = pending.pop()
            if name in closure:
                continue
            closure.add(name)
            if len(packages[name]) != 1:
                raise ValueError("Ambiguous dependency version; manual review required")
            pending.extend(dep.split()[0] for dep in packages[name][0].get("dependencies", []))
        components = manifest["components"]
        if len(components) != len(closure) or {item["name"] for item in components} != closure:
            raise ValueError("Reviewed set differs from Windows lock dependency roots")
        for component in components:
            name, version = component["name"], component["version"]
            locked = packages[name][0]
            if locked["version"] != version or locked["checksum"] != component["archiveSha256"]:
                raise ValueError("Component differs from exact publisher lock")
            if component["archiveVerified"]:
                folder = evidence / "accesskit-crates" / f"{name}-{version}"
                verify_hash(evidence / "accesskit-crates" / f"{name}-{version}.crate", locked["checksum"])
                verify_hash(folder / "Cargo.toml", component["metadataSha256"])
            else:
                verify_hash(evidence / "sources" / f"{name}-Cargo.toml", component["metadataSha256"])
            snapshot = evidence / "advisories" / f"{name}.json"
            verify_hash(snapshot, component["advisorySnapshot"]["responseSha256"])
            if len(json.loads(snapshot.read_text(encoding="utf-8"))) != component["advisorySnapshot"]["matchingEntries"]:
                raise ValueError("Advisory snapshot count differs")
    return {"components": len(manifest["components"]),
            "verifiedArchives": sum(item["archiveVerified"] for item in manifest["components"]),
            "noticeFiles": len(notices), "distributionReview": "pending"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", type=Path)
    args = parser.parse_args()
    print("ACCESSKIT_REVIEW_INTEGRITY_PASS", json.dumps(verify(args.workspace, args.evidence)))


if __name__ == "__main__":
    main()
