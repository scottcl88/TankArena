"""Compare static archive members with verified official Rust standard-library rlibs."""
import argparse
import hashlib
import json
from pathlib import Path


def members(data):
    if data[:8] != b"!<arch>\n":
        raise ValueError("Expected a regular ar/COFF archive")
    offset, names = 8, b""
    while offset < len(data):
        if offset + 60 > len(data):
            raise ValueError("Truncated archive header")
        header = data[offset:offset + 60]
        if header[58:60] != b"`\n":
            raise ValueError("Invalid archive header")
        size = int(header[48:58])
        if size < 0 or offset + 60 + size + size % 2 > len(data):
            raise ValueError("Truncated archive member")
        name = header[:16].decode("ascii").strip()
        payload = data[offset + 60:offset + 60 + size]
        offset += 60 + size + size % 2
        if name == "//":
            names = payload
            continue
        if name in ("/", "/SYM64/"):
            continue
        if name.startswith("/") and name[1:].isdigit():
            start = int(name[1:])
            if start >= len(names):
                raise ValueError("Long-name offset outside table")
            endings = [end for end in (names.find(b"\0", start), names.find(b"/\n", start)) if end >= 0]
            if not endings:
                raise ValueError("Missing long-name terminator")
            name = names[start:min(endings)].decode("ascii")
        elif name.startswith("#1/"):
            raise ValueError("BSD extended archive names are not supported by this Windows check")
        else:
            name = name.rstrip("/")
        yield name, payload


def compare(library, std_directory):
    actual = {}
    for name, data in members(library.read_bytes()):
        digest = hashlib.sha256(data).hexdigest()
        actual.setdefault(digest, []).append(name)
    results = []
    for path in sorted(std_directory.glob("*.rlib")):
        matches = []
        for name, data in members(path.read_bytes()):
            digest = hashlib.sha256(data).hexdigest()
            if digest in actual:
                matches.append({"officialMember": name, "accesskitMembers": actual[digest],
                                "sha256": digest, "bytes": len(data),
                                "kind": "object" if name.endswith(".o") else "import/other record"})
        if matches:
            results.append({"rlib": path.name, "rlibSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                            "objectMatches": sum(item["kind"] == "object" for item in matches),
                            "otherMatches": sum(item["kind"] != "object" for item in matches), "matches": matches})
    if not any(item["rlib"].startswith("libcompiler_builtins-") and item["objectMatches"] for item in results):
        raise ValueError("No matching compiler-builtins objects")
    return {"librarySha256": hashlib.sha256(library.read_bytes()).hexdigest(),
            "scope": "Identical archived member bytes; not complete final executable reachability or LTO code provenance",
            "rlibs": results}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--library", required=True, type=Path)
    parser.add_argument("--std-directory", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    result = compare(args.library, args.std_directory)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print("RUST_ARCHIVE_OBJECT_MATCH_PASS", json.dumps([
        {key: item[key] for key in ("rlib", "objectMatches", "otherMatches")} for item in result["rlibs"]]))


if __name__ == "__main__":
    main()
