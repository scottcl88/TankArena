"""Verify retained Mesa notice/source/object evidence; never execute upstream generators."""
import argparse
import ast
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import tarfile
import zipfile

from compare_rust_archive_objects import members
from extract_native_legal import comments, python_comments
from verify_angle_review import checked_path, verify_hash


def archive_files(path, root):
    result = {}
    with tarfile.open(path) as archive:
        seen = set()
        for item in archive:
            name = PurePosixPath(item.name)
            if name.is_absolute() or ".." in name.parts or "\\" in item.name:
                raise ValueError("Unsafe source archive path")
            if item.name != root and not item.name.startswith(root + "/"):
                raise ValueError("Unexpected archive root")
            if item.name in seen:
                raise ValueError("Duplicate archive member")
            seen.add(item.name)
            if item.isfile():
                result[item.name[len(root) + 1:]] = archive.extractfile(item).read()
            elif not (item.isdir() or item.issym()):
                raise ValueError("Unexpected archive type")
            # Links are metadata only. No extraction or following targets.
    return result


def patched_files(source, patch):
    """Apply exact unified hunks in memory with no fuzzy context or shell execution."""
    result = {}
    sections = re.split(rb"(?m)^diff --git ", patch)[1:]
    for section in sections:
        match = re.search(rb"(?m)^--- a/godot-mesa/(.+)$", section)
        if not match:
            raise ValueError("Unexpected publisher patch path")
        path = match[1].decode()
        original = source[path].replace(b"\r\n", b"\n").splitlines(keepends=True)
        output = []
        cursor = 0
        hunks = re.split(rb"(?m)^@@ ", section)[1:]
        for hunk in hunks:
            header, body = hunk.split(b"\n", 1)
            numbers = re.match(rb"-(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@", header)
            if not numbers:
                raise ValueError("Invalid patch hunk")
            start = int(numbers[1]) - 1
            if start < cursor:
                raise ValueError("Overlapping patch hunk")
            output.extend(original[cursor:start])
            cursor = start
            old_count = new_count = 0
            for line in body.splitlines(keepends=True):
                if line.startswith((b" ", b"-")):
                    if cursor >= len(original) or original[cursor] != line[1:]:
                        raise ValueError("Publisher patch context differs: " + path)
                    cursor += 1
                    old_count += 1
                if line.startswith((b" ", b"+")):
                    output.append(line[1:])
                    new_count += 1
                elif not line.startswith(b"-"):
                    raise ValueError("Unexpected patch line")
            if old_count != int(numbers[2] or 1) or new_count != int(numbers[4] or 1):
                raise ValueError("Patch hunk count differs")
        output.extend(original[cursor:])
        result[path] = b"".join(output)
    return result


def template_notices(data):
    result = []
    for node in ast.walk(ast.parse(data.decode("utf-8"))):
        if isinstance(node, ast.Constant) and isinstance(node.value, str):
            payload = node.value.encode()
            for item in comments(payload):
                result.append({"line": node.lineno,
                               "literalSha256": hashlib.sha256(payload).hexdigest(),
                               "sha256": item["sha256"]})
    return result


def verify(workspace, evidence=False):
    record = json.loads((workspace / "packaging/engine-build/mesa-review.json").read_bytes())
    if record["schemaVersion"] != 1 or record["library"]["members"] != 309:
        raise ValueError("Mesa inventory differs")
    for item in record["notices"]:
        verify_hash(checked_path(workspace, item["path"]), item["sha256"])
    blocks = {}
    for item in record["legalComments"]:
        if hashlib.sha256(item["text"].encode()).hexdigest() != item["sha256"] or item["sha256"] in blocks:
            raise ValueError("Mesa attribution hash/identity differs")
        blocks[item["sha256"]] = item["text"]
    files = record["files"]
    compiled = [x for x in files if x["role"] == "compiled source"]
    headers = [x for x in files if x["role"] == "supplied header"]
    if len(compiled) != 299 or len(headers) != 408 or len(record["generatedObjects"]) != 10:
        raise ValueError("Mesa source coverage differs")
    for item in files + record["generators"]:
        for notice in item["legalComments"] + item.get("templateNotices", []):
            if notice["sha256"] not in blocks:
                raise ValueError("Missing Mesa attribution association")
    if evidence:
        for key in ("sourceArchive", "wrapperArchive", "binaryArchive", "library"):
            verify_hash(checked_path(workspace, record[key]["path"]), record[key]["sha256"])
        source = archive_files(workspace / record["sourceArchive"]["path"], "mesa-" + record["mesaRevision"])
        wrapper = archive_files(workspace / record["wrapperArchive"]["path"], "godot-nir-static-" + record["wrapperRevision"])
        patch = wrapper["godot-patches/01_godot_nir_goodies.patch"]
        modified = patched_files(source, patch)
        objects = dict(members((workspace / record["library"]["path"]).read_bytes()))
        with zipfile.ZipFile(workspace / record["binaryArchive"]["path"]) as archive:
            actual_headers = {x for x in archive.namelist() if x.endswith(".h")}
            if actual_headers != {x["archiveMember"] for x in headers}:
                raise ValueError("Mesa supplied header coverage differs")
            for item in files:
                data = source[item["path"]] if item["role"] == "compiled source" else archive.read(item["archiveMember"])
                if hashlib.sha256(data).hexdigest() != item["sha256"]:
                    raise ValueError("Mesa source/header hash differs")
                actual = [{k: x[k] for k in ("offset", "bytes", "sha256")} for x in comments(data)]
                if actual != item["legalComments"]:
                    raise ValueError("Mesa source attribution differs")
                if item["role"] == "compiled source":
                    if hashlib.sha256(objects[item["member"]]).hexdigest() != item["objectSha256"]:
                        raise ValueError("Mesa object hash differs")
                    transformed = modified.get(item["path"], data)
                    if hashlib.sha256(transformed).hexdigest() != item["publisherSourceSha256"]:
                        raise ValueError("Mesa publisher source association differs")
                elif item["path"] in source:
                    transformed = modified.get(item["path"], source[item["path"]])
                    if transformed.replace(b"\r\n", b"\n") != data.replace(b"\r\n", b"\n"):
                        raise ValueError("Unassociated Mesa header modification")
            for item in record["generators"]:
                data = source[item["path"]]
                if hashlib.sha256(data).hexdigest() != item["sha256"]:
                    raise ValueError("Mesa generator hash differs")
                actual = [{k: x[k] for k in ("offset", "bytes", "sha256")} for x in python_comments(data)]
                if actual != item["legalComments"] or template_notices(data) != item["templateNotices"]:
                    raise ValueError("Mesa generator attribution differs")
            for item in record["generatedObjects"]:
                if hashlib.sha256(objects[item["member"]]).hexdigest() != item["sha256"]:
                    raise ValueError("Mesa generated object differs")
                if not item["generators"] or any(x not in {g["path"] for g in record["generators"]} for x in item["generators"]):
                    raise ValueError("Unassociated Mesa generated object")
        for notice in record["notices"]:
            if "sourceArchiveMember" in notice:
                if (workspace / notice["path"]).read_bytes() != source[notice["sourceArchiveMember"]]:
                    raise ValueError("Mesa upstream notice differs")
        for item in record["generatorData"]:
            if hashlib.sha256(source[item["path"]]).hexdigest() != item["sha256"]:
                raise ValueError("Mesa generator data differs")
        if (workspace / record["notices"][4]["path"]).read_bytes() != wrapper["LICENSE.md"]:
            raise ValueError("Mesa wrapper notice differs")
    return {"compiledSources": len(compiled), "headers": len(headers), "generatedObjects": 10,
            "notices": len(record["notices"]), "evidence": evidence}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--evidence", action="store_true")
    args = parser.parse_args()
    print("MESA_REVIEW_PASS", json.dumps(verify(args.workspace, args.evidence)))
