"""Verify bounded ANGLE/zlib advisory evidence; never grant distribution clearance."""
import argparse
import json
from pathlib import Path
import re

from inspect_native_linkage import text_section
from verify_angle_review import checked_path, verify_hash


def verify(workspace, evidence=None, candidate=False):
    manifest = json.loads((workspace / "packaging/engine-build/angle-review.json").read_text(encoding="utf-8"))
    record = manifest["advisoryReview"]
    review = json.loads(verify_hash(checked_path(workspace, record["path"]), record["sha256"]))
    if not review["remaining"] or review["reviewStatus"] != "partial; not distribution clearance":
        raise ValueError("Expected partial advisory review")
    if review["zlibRevision"] != manifest["zlibRevision"] or review["angleRevision"] != manifest["angleRevision"]:
        raise ValueError("Advisory source revision differs")
    if len(review["zlibAuditDispositions"]) != record["auditFindings"] or len(review["angleCnaRecords"]) != record["cnaRecords"]:
        raise ValueError("Advisory count differs")
    if evidence:
        snapshots = {}
        for item in review["primarySnapshots"]:
            data = verify_hash(checked_path(evidence, item["evidenceFile"]), item["sha256"])
            if item["file"].startswith("CVE-"):
                cve = json.loads(data)
                snapshots[cve["cveMetadata"]["cveId"]] = cve
        for item in review["angleCnaRecords"]:
            cve = snapshots[item["id"]]
            metadata, cna = cve["cveMetadata"], cve["containers"]["cna"]
            if metadata["state"] != "PUBLISHED" or metadata["assignerShortName"] != item["assigner"]:
                raise ValueError("CNA provenance differs")
            affected = cna["affected"][0]
            if affected["product"] != item["product"] or affected["versions"][0]["lessThan"] != item["fixedChromeVersion"]:
                raise ValueError("Published Chrome range differs")
        for item in review["sourceEvidence"]:
            verify_hash(checked_path(evidence, item["file"]), item["sha256"])
    if candidate:
        for item in review["candidateMapEvidence"]:
            map_path = checked_path(workspace, item["mapPath"])
            data = verify_hash(map_path, item["mapSha256"]).decode("utf-8")
            ordinary = checked_path(workspace, item["ordinaryPath"])
            diagnostic = checked_path(workspace, item["diagnosticPath"])
            verify_hash(ordinary, item["ordinarySha256"])
            verify_hash(diagnostic, item["diagnosticSha256"])
            if text_section(ordinary) != item["textSection"] or text_section(diagnostic) != item["textSection"]:
                raise ValueError("Candidate map code identity differs")
            for group in ("observedSymbols", "positiveControls"):
                for symbol, expected in item[group].items():
                    actual = len(re.findall(r"^\s+[0-9a-fA-F]{4}:[0-9a-fA-F]{8}\s+" + re.escape(symbol) + r"\s", data, re.M))
                    if actual != expected or (group == "positiveControls" and actual < 1):
                        raise ValueError("Candidate map symbol evidence differs")
    return {"auditFindings": record["auditFindings"], "cnaRecords": record["cnaRecords"],
            "distributionReview": "pending"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", type=Path)
    parser.add_argument("--candidate", action="store_true")
    args = parser.parse_args()
    print("ANGLE_ADVISORY_REVIEW_PASS", json.dumps(verify(args.workspace, args.evidence, args.candidate)))


if __name__ == "__main__":
    main()
