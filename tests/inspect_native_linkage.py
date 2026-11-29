"""Record MSVC static library map contributions and verify diagnostic code identity."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct

LIBRARIES = ("accesskit", "libEGL.windows.x86_64", "libGLES.windows.x86_64",
             "libNIR.windows.x86_64", "libANGLE.windows.x86_64")


def text_section(path):
    data = path.read_bytes()
    if data[:2] != b"MZ":
        raise ValueError("Expected a Windows executable")
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe:pe + 4] != b"PE\0\0":
        raise ValueError("Invalid PE header")
    count = struct.unpack_from("<H", data, pe + 6)[0]
    optional_size = struct.unpack_from("<H", data, pe + 20)[0]
    offset = pe + 24 + optional_size
    for index in range(count):
        section = offset + 40 * index
        if data[section:section + 8].rstrip(b"\0") == b".text":
            rva, size, start = struct.unpack_from("<III", data, section + 12)
            if start + size > len(data):
                raise ValueError("Truncated code section")
            return {"rva": rva, "rawSize": size,
                    "sha256": hashlib.sha256(data[start:start + size]).hexdigest()}
    raise ValueError("Missing code section")


def inspect(baseline, diagnostic, map_path):
    original, mapped = text_section(baseline), text_section(diagnostic)
    if original != mapped:
        raise ValueError("Diagnostic code differs from the validated baseline")
    counts = dict.fromkeys(LIBRARIES, 0)
    samples = {name: [] for name in LIBRARIES}
    pattern = re.compile(r"^\s+[0-9A-Fa-f]{4}:[0-9A-Fa-f]{8}\s+(\S+)\s+[0-9A-Fa-f]{16}\s+(?:f\s+)?(?:i\s+)?(\S+)\s*$")
    with map_path.open(encoding="utf-8", errors="strict") as stream:
        for line in stream:
            match = pattern.match(line)
            if not match:
                continue
            symbol, source = match.groups()
            library = source.split(":", 1)[0]
            if library in counts:
                counts[library] += 1
                if len(samples[library]) < 3:
                    samples[library].append({"symbol": symbol, "object": source})
    if any(count == 0 for count in counts.values()):
        raise ValueError("Missing expected static library contribution")
    return {"scope": "MSVC public-symbol map entries, not runtime usage or exhaustive dependencies",
            "baselineSha256": hashlib.sha256(baseline.read_bytes()).hexdigest(),
            "diagnosticSha256": hashlib.sha256(diagnostic.read_bytes()).hexdigest(),
            "mapSha256": hashlib.sha256(map_path.read_bytes()).hexdigest(),
            "textSectionIdentical": True, "textSection": original,
            "publicSymbolCounts": counts, "samples": samples}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline", required=True, type=Path)
    parser.add_argument("--diagnostic", required=True, type=Path)
    parser.add_argument("--map", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    result = inspect(args.baseline, args.diagnostic, args.map)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print("STATIC_NATIVE_MAP_PASS", json.dumps(result["publicSymbolCounts"]))


if __name__ == "__main__":
    main()
