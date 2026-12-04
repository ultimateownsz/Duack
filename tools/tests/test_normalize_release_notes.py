"""Behavior tests for tools/normalize_release_notes.py (stdlib only): the

release body git-cliff renders must list each merged change once and spell the
known scopes the way the repo spells them."""

import io
import sys
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import normalize_release_notes as nrn  # noqa: E402

NOTES = """## [0.1.0-preview.6] - 2026-12-04
[Compare v0.1.0-preview.5...v0.1.0-preview.6](https://github.com/ultimateownsz/Duack/compare/v0.1.0-preview.5...v0.1.0-preview.6)

### Release

#### Internal

- Generate per-release notes from the tagged delta
- Generate per-release notes from the tagged delta (#145)

### Ci

#### Fixed

- Scope the tools paths to the Python tooling, not the C# CLI
"""


class DedupeTests(unittest.TestCase):
    def test_drops_the_ref_less_twin_of_a_referenced_bullet(self):
        text, stats = nrn.normalize(NOTES)

        self.assertEqual(text.count("Generate per-release notes"), 1)
        self.assertIn("- Generate per-release notes from the tagged delta (#145)", text)
        self.assertEqual(stats["duplicates_removed"], 1)

    def test_collapses_an_exact_duplicate_within_a_run(self):
        one_run = (
            "### General\n\n#### Added\n\n"
            "- No-op commit to retrigger workflow triggers\n"
            "- No-op commit to retrigger workflow triggers\n"
        )

        text, stats = nrn.normalize(one_run)

        self.assertEqual(text.count("- No-op commit"), 1)
        self.assertEqual(stats["duplicates_removed"], 1)

    def test_keeps_two_referenced_bullets_with_different_references(self):
        run = (
            "### General\n\n#### Added\n\n"
            "- A shared sentence (#1)\n"
            "- A shared sentence (#2)\n"
        )

        text, stats = nrn.normalize(run)

        self.assertIn("(#1)", text)
        self.assertIn("(#2)", text)
        self.assertEqual(stats["duplicates_removed"], 0)

    def test_keeps_a_multi_reference_bullet_and_drops_its_bare_twin(self):
        run = (
            "### General\n\n#### Added\n\n"
            "- One change\n"
            "- One change (#144, #145)\n"
        )

        text, stats = nrn.normalize(run)

        self.assertIn("- One change (#144, #145)", text)
        self.assertNotIn("- One change\n-", text)
        self.assertEqual(stats["duplicates_removed"], 1)

    def test_does_not_dedupe_across_sections(self):
        run = (
            "### Release\n\n#### Internal\n\n"
            "- A sentence\n\n"
            "### Tools\n\n#### Internal\n\n"
            "- A sentence\n"
        )

        text, stats = nrn.normalize(run)

        self.assertEqual(text.count("- A sentence"), 2)
        self.assertEqual(stats["duplicates_removed"], 0)

    def test_keeps_similar_but_different_bullets(self):
        run = (
            "### General\n\n#### Added\n\n"
            "- Add a thing\n"
            "- Add a thing twice\n"
        )

        text, stats = nrn.normalize(run)

        self.assertIn("- Add a thing\n", text)
        self.assertIn("- Add a thing twice", text)
        self.assertEqual(stats["duplicates_removed"], 0)


class HeadingCasingTests(unittest.TestCase):
    def test_canonicalises_the_known_scopes(self):
        text, _ = nrn.normalize(
            "### Ci\n\n### Net8\n\n### Webaudio\n\n### Mono game\n"
        )

        self.assertIn("### CI", text)
        self.assertIn("### .NET 8", text)
        self.assertIn("### WebAudio", text)
        self.assertIn("### MonoGame", text)

    def test_leaves_unknown_and_non_scope_headings_alone(self):
        text, stats = nrn.normalize(
            "## [0.1.0-preview.6] - 2026-12-04\n\n"
            "### Player settings\n\n#### Internal\n\n- A note\n"
        )

        self.assertIn("### Player settings", text)
        self.assertIn("#### Internal", text)
        self.assertIn("## [0.1.0-preview.6]", text)
        self.assertEqual(stats["headings_renamed"], 0)

    def test_counts_only_real_renames(self):
        _, stats = nrn.normalize("### CI\n\n### Tools\n")

        self.assertEqual(stats["headings_renamed"], 0)


class WholeFileTests(unittest.TestCase):
    def test_leaves_the_heading_compare_link_and_order_untouched(self):
        text, _ = nrn.normalize(NOTES)

        self.assertTrue(text.startswith("## [0.1.0-preview.6] - 2026-12-04\n"))
        self.assertIn(
            "[Compare v0.1.0-preview.5...v0.1.0-preview.6]", text
        )
        self.assertLess(text.index("### Release"), text.index("### CI"))

    def test_is_idempotent(self):
        once, first = nrn.normalize(NOTES)
        twice, second = nrn.normalize(once)

        self.assertEqual(twice, once)
        self.assertEqual(first["duplicates_removed"], 1)
        self.assertEqual(second["duplicates_removed"], 0)
        self.assertEqual(second["headings_renamed"], 0)


class FileNormalizeTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)

    def run_cli(self, *args):
        stdout = io.StringIO()
        with redirect_stdout(stdout):
            code = nrn.main(list(args))
        return code, stdout.getvalue()

    def test_cli_rewrites_the_file_and_reports_what_changed(self):
        path = self.root / "release-notes.md"
        path.write_text(NOTES, encoding="utf-8")

        code, output = self.run_cli(str(path))

        self.assertEqual(code, 0)
        self.assertIn("1 duplicate", output)
        self.assertIn("1 scope heading", output)
        self.assertEqual(
            path.read_text(encoding="utf-8").count("Generate per-release notes"), 1
        )

    def test_cli_says_when_there_is_nothing_to_do(self):
        path = self.root / "release-notes.md"
        clean = "## [0.1.0-preview.6] - 2026-12-04\n\n### Tools\n\n- One note\n"
        path.write_text(clean, encoding="utf-8")

        code, output = self.run_cli(str(path))

        self.assertEqual(code, 0)
        self.assertIn("already normal", output)
        self.assertEqual(path.read_text(encoding="utf-8"), clean)

    def test_cli_preserves_crlf_line_endings(self):
        path = self.root / "release-notes.md"
        path.write_bytes(NOTES.replace("\n", "\r\n").encode("utf-8"))

        code, _ = self.run_cli(str(path))

        self.assertEqual(code, 0)
        data = path.read_bytes().decode("utf-8")
        self.assertEqual(data.count("\n"), data.count("\r\n"))


if __name__ == "__main__":
    unittest.main()
