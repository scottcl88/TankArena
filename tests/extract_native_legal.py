"""Extract native legal comments while skipping quoted source templates."""
import re
import hashlib
import io
import tokenize

from verify_angle_source_review import legal_comments


TOKENS = re.compile(
    rb'R"(?P<delimiter>[^\s\\()]{0,16})\(.*?\)(?P=delimiter)"'
    rb'|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\''
    rb'|(?P<comment>/\*.*?\*/|//[^\r\n]*(?:\r?\n[ \t]*//[^\r\n]*)*)', re.S)


def comments(data):
    result = []
    for token in TOKENS.finditer(data):
        if token.group("comment") is None:
            continue
        block = token.group("comment")
        records = legal_comments(block)
        if not records and re.search(rb"public domain|SPDX-License-Identifier|permission is hereby granted", block, re.I):
            records = [{"offset": 0, "bytes": len(block), "sha256": hashlib.sha256(block).hexdigest(),
                        "text": block.decode("utf-8")}]
        for item in records:
            item["offset"] += token.start("comment")
            result.append(item)
    return result


def python_comments(data):
    """Read comment tokens only; never execute or retain generator implementation."""
    lines = data.decode("utf-8").splitlines(keepends=True)
    groups = []
    current = []
    previous_line = -2
    for token in tokenize.tokenize(io.BytesIO(data).readline):
        if token.type != tokenize.COMMENT:
            continue
        if current and token.start[0] > previous_line + 1:
            groups.append(current)
            current = []
        current.append(token)
        previous_line = token.end[0]
    if current:
        groups.append(current)
    result = []
    for group in groups:
        text = "\n".join(x.string for x in group)
        if not re.search(r"copyright|SPDX-License-Identifier|public domain", text, re.I):
            continue
        line, column = group[0].start
        offset = len("".join(lines[:line - 1]).encode()) + len(lines[line - 1][:column].encode())
        payload = text.encode()
        result.append({"offset": offset, "bytes": len(payload), "sha256": hashlib.sha256(payload).hexdigest(), "text": text})
    return result
