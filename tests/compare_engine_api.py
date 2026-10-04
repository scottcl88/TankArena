"""Compare Godot native APIs, allowing only the explicit custom build identity."""
import argparse
import hashlib
import json
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("official", type=Path)
parser.add_argument("candidate", type=Path)
args = parser.parse_args()
official, candidate = [json.loads(path.read_text(encoding="utf-8")) for path in (args.official, args.candidate)]
identity_fields = ("version_build", "version_full_name")
for key in identity_fields:
    del official["header"][key]
    del candidate["header"][key]
if official != candidate:
    raise SystemExit("Native API differs beyond the custom build identity.")
print(json.dumps({
    "result": "NATIVE_API_MATCH_PASS",
    "excludedIdentityFields": identity_fields,
    "officialSha256": hashlib.sha256(args.official.read_bytes()).hexdigest(),
    "candidateSha256": hashlib.sha256(args.candidate.read_bytes()).hexdigest(),
}))
