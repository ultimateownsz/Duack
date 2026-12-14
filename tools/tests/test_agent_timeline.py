"""Behavior tests for tools/agent_timeline.py (stdlib only): the orchestrator's
watchdog must see one line per tool call with elapsed minutes and the gap since
the previous call, skipping transcript lines that carry no tool use, so a long
gap shows what an agent waited on."""

import io
import json
import sys
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import agent_timeline as at  # noqa: E402


def write_log(lines):
    f = tempfile.NamedTemporaryFile(
        "w", suffix=".jsonl", delete=False, encoding="utf-8"
    )
    for line in lines:
        f.write(json.dumps(line) + "\n")
    f.close()
    return f.name


def run(log_path):
    out = io.StringIO()
    code = at.main([log_path])
    return code, out


def tool_use(name, ts, **fields):
    return {
        "timestamp": ts,
        "message": {"content": [{"type": "tool_use", "name": name,
                                 "input": fields}]},
    }


class TimelineTests(unittest.TestCase):
    def test_one_line_per_tool_call_with_gap(self):
        path = write_log([
            tool_use("Bash", "2026-12-14T10:00:00Z",
                     description="dotnet test tests/Duack.Tests"),
            tool_use("Read", "2026-12-14T10:03:30Z", file_path="src/Duack/Mix.cs"),
        ])
        with redirect_stdout(io.StringIO()) as out:
            at.main([path])
        lines = out.getvalue().strip().splitlines()
        self.assertEqual(len(lines), 3)
        self.assertIn("0m", lines[0])
        self.assertIn("dotnet test", lines[0])
        self.assertIn("210s", lines[1])
        self.assertIn("2 tool calls", lines[2])

    def test_skips_non_tool_use_lines(self):
        path = write_log([
            {"timestamp": "2026-12-14T10:00:00Z", "message": "assistant text"},
            {"timestamp": "2026-12-14T10:00:01Z",
             "message": {"content": [{"type": "text", "text": "hi"}]}},
            "not json at all",
            tool_use("Grep", "2026-12-14T10:00:02Z", pattern="DuckMixer"),
        ])
        with redirect_stdout(io.StringIO()) as out:
            at.main([path])
        lines = out.getvalue().strip().splitlines()
        self.assertEqual(len(lines), 2)
        self.assertIn("Grep", lines[0])
        self.assertIn("1 tool calls", lines[1])

    def test_missing_path_reports_and_exits_nonzero(self):
        code = at.main(["/no/such/transcript.jsonl"])
        self.assertNotEqual(code, 0)


if __name__ == "__main__":
    unittest.main()
