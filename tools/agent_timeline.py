#!/usr/bin/env python3
"""Agent transcript timeline for the orchestrator's watchdog.

Run from the repository root:

    python tools/agent_timeline.py <agent transcript .jsonl>

Prints one line per tool call - elapsed minutes since the first call and the
gap since the previous one - so a long gap shows what an agent waited on
without reading the transcript itself. Standard library only.
"""

import json
import sys
from datetime import datetime


def parse_rows(path):
    rows = []
    with open(path, encoding="utf-8") as fh:
        for line in fh:
            try:
                d = json.loads(line)
            except Exception:
                continue
            if not isinstance(d, dict):
                continue
            ts = d.get("timestamp")
            message = d.get("message", {})
            if not isinstance(message, dict):
                continue
            content = message.get("content")
            if not isinstance(content, list) or not ts:
                continue
            for block in content:
                if block.get("type") != "tool_use":
                    continue
                i = block.get("input", {})
                desc = (i.get("description") or i.get("command")
                        or i.get("file_path") or i.get("pattern") or "")
                rows.append((ts, block.get("name", "?"),
                             str(desc).replace("\n", " ")[:110]))
    return rows


def print_timeline(rows):
    t0 = None
    prev = None
    for ts, name, desc in rows:
        t = datetime.fromisoformat(ts.replace("Z", "+00:00"))
        t0 = t if t0 is None else t0
        gap = (t - prev).total_seconds() if prev else 0
        prev = t
        print(f"{int((t - t0).total_seconds() // 60):3d}m "
              f"+{int(gap):4d}s {name:6s} {desc}")
    print(len(rows), "tool calls")


def main(argv):
    if len(argv) != 1:
        print("usage: agent_timeline.py <agent transcript .jsonl>",
              file=sys.stderr)
        return 2
    try:
        rows = parse_rows(argv[0])
    except OSError as exc:
        print(f"cannot read transcript: {exc}", file=sys.stderr)
        return 1
    print_timeline(rows)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
