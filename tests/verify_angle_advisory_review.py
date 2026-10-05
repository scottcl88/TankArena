"""Verify bounded ANGLE/zlib advisory evidence; never grant distribution clearance."""
import argparse
import hashlib
import json
from pathlib import Path
import re

from inspect_native_linkage import text_section
from verify_angle_review import checked_path, verify_hash
from verify_angle_source_review import archive_files


def verify_fixes(workspace, manifest, advisory, evidence=None, candidate=False):
    record = manifest["fixReview"]
    review = json.loads(verify_hash(checked_path(workspace, record["path"]), record["sha256"]))
    mappings = review["mappings"]
    if (review["angleRevision"] != manifest["angleRevision"] or
            review["reviewStatus"] != "partial; not distribution clearance" or not review["remaining"]):
        raise ValueError("Expected bounded fix review")
    if (len(mappings) != record["mappings"] or
            sum(len(x["commits"]) for x in mappings) != record["commits"]):
        raise ValueError("Fix mapping count differs")
    if {x["id"] for x in mappings} != {x["id"] for x in advisory["angleCnaRecords"]}:
        raise ValueError("Fix CVE association differs")
    coverage_record = manifest["sourceReview"]
    if review["compiledCoverage"] != {k: coverage_record[k] for k in ("path", "sha256")}:
        raise ValueError("Fix compiled coverage differs")
    coverage = json.loads(verify_hash(checked_path(workspace, coverage_record["path"]), coverage_record["sha256"]))
    units = {x["sourcePath"]: x for x in coverage["translationUnits"]}
    sources = None
    map_text = {x["target"]: verify_hash(checked_path(workspace, x["mapPath"]), x["mapSha256"]).decode("utf-8")
                for x in advisory["candidateMapEvidence"]} if candidate else {}
    if review["sourceArchive"] != coverage_record["sourceArchive"]:
        raise ValueError("Fix source archive differs")
    if evidence:
        source_record = review["sourceArchive"]
        source_path = checked_path(evidence, source_record["evidenceFile"])
        verify_hash(source_path, source_record["sha256"])
        sources = archive_files(source_path, "angle-" + manifest["angleRevision"])
    for mapping in mappings:
        if mapping["status"] != "open" or not mapping["sourceObservations"] or not mapping["commits"]:
            raise ValueError("Fix mapping must remain open with evidence")
        issue_url = "https://issues.chromium.org/issues/" + mapping["issue"]
        if mapping["issueUrl"] != issue_url:
            raise ValueError("Fix issue association differs")
        changed = {p for c in mapping["commits"] for p in c["changedPaths"]}
        added_lines = {}
        if evidence:
            snapshot = next(x for x in advisory["primarySnapshots"] if x["file"] == mapping["id"] + ".json")
            cve = json.loads(verify_hash(checked_path(evidence, snapshot["evidenceFile"]), snapshot["sha256"]))
            if issue_url not in {x["url"] for x in cve["containers"]["cna"]["references"]}:
                raise ValueError("CNA fix issue association differs")
            for commit in mapping["commits"]:
                data = json.loads(verify_hash(checked_path(evidence, commit["evidenceFile"]), commit["sha256"]))
                if (data["sha"] != commit["revision"] or
                        not re.search(r"\bBug:.*\b" + re.escape(mapping["issue"]) + r"\b", data["commit"]["message"]) or
                        sorted(x["filename"] for x in data["files"]) != commit["changedPaths"]):
                    raise ValueError("Upstream fix commit association differs")
                for item in data["files"]:
                    added_lines.setdefault(item["filename"], []).extend(
                        line[1:] for line in item.get("patch", "").splitlines() if line.startswith("+"))
        for observation in mapping["sourceObservations"]:
            path = observation["path"]
            if path not in changed or not re.fullmatch(r"[A-Za-z_][A-Za-z0-9_]*", observation["introducedIdentifier"]):
                raise ValueError("Fix source observation differs")
            unit = units.get(path)
            if observation["suppliedMember"] != (unit["member"] if unit else None):
                raise ValueError("Fix supplied member differs")
            if observation["mapMember"] != Path(path).stem + ".windows.x86_64.obj":
                raise ValueError("Fix map member differs")
            if unit and observation["sha256"] != unit["sourceSha256"]:
                raise ValueError("Fix source association differs")
            if sources is not None:
                data = sources[path]
                if (hashlib.sha256(data).hexdigest() != observation["sha256"] or
                        data.count(observation["introducedIdentifier"].encode()) != observation["sourceOccurrences"]):
                    raise ValueError("Fix source identifier observation differs")
                if not any(observation["introducedIdentifier"] in line for line in added_lines.get(path, [])):
                    raise ValueError("Fix identifier absent from upstream additions")
            if candidate:
                for target, data in map_text.items():
                    if data.count(observation["mapMember"]) != observation["candidateMapOccurrences"][target]:
                        raise ValueError("Fix candidate member observation differs")
    return record["mappings"]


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
    fixes = verify_fixes(workspace, manifest, review, evidence, candidate)
    return {"auditFindings": record["auditFindings"], "cnaRecords": record["cnaRecords"], "fixMappings": fixes,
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
