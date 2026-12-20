"""Behavior tests for tools/promote_changelog.py (stdlib only): the main
changelog's Unreleased section becomes a dated version section, the skills
changelog's Unreleased section folds under the version heading, and a missing section
leaves the file untouched so the two promotions stay independent."""

import io
import sys
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import promote_changelog as pc  # noqa: E402

VERSION = "0.1.0-preview.6"
DATE = "2026-12-03"

MAIN = """# Changelog

## [Unreleased]

### Added

- A new thing. (#144)

### Fixed

- A fixed thing. (#144)

## [0.1.0-preview.5] - 2026-11-01

### Added

- An older thing.
"""

SKILLS = """# Skills changelog

## Unreleased

- crossfade - a new skill note (#144)

## 2026-11-30

- audio-core - an older note (#119)
"""

CRLF_MAIN = MAIN.replace("\n", "\r\n")
CRLF_SKILLS = SKILLS.replace("\n", "\r\n")


class MainChangelogTests(unittest.TestCase):
    def test_promotes_unreleased_body_under_a_dated_version_heading(self):
        text, promoted = pc.promote_main(MAIN, VERSION, DATE)

        self.assertTrue(promoted)
        self.assertIn(f"## [Unreleased]\n\n## [{VERSION}] - {DATE}\n", text)
        self.assertIn(
            f"## [{VERSION}] - {DATE}\n\n### Added\n\n- A new thing. (#144)\n\n"
            "### Fixed\n\n- A fixed thing. (#144)\n\n"
            "## [0.1.0-preview.5] - 2026-11-01",
            text,
        )
        self.assertEqual(text.count("- A new thing. (#144)"), 1)
        self.assertLess(text.index("## [Unreleased]"), text.index(f"## [{VERSION}]"))
        self.assertLess(text.index(f"## [{VERSION}]"), text.index("## [0.1.0-preview.5]"))

    def test_leaves_file_untouched_when_unreleased_is_absent(self):
        text = "# Changelog\n\n## [0.1.0-preview.5] - 2026-11-01\n"
        promoted_text, promoted = pc.promote_main(text, VERSION, DATE)

        self.assertFalse(promoted)
        self.assertEqual(promoted_text, text)

    def test_empty_unreleased_section_becomes_an_empty_version_section(self):
        text = "# Changelog\n\n## [Unreleased]\n\n## [0.1.0-preview.5] - 2026-11-01\n"
        promoted_text, promoted = pc.promote_main(text, VERSION, DATE)

        self.assertTrue(promoted)
        self.assertIn(f"## [Unreleased]\n\n## [{VERSION}] - {DATE}\n", promoted_text)
        self.assertIn(f"## [{VERSION}] - {DATE}\n\n## [0.1.0-preview.5]", promoted_text)

    def test_promoting_twice_does_not_add_a_second_version_section(self):
        once, promoted = pc.promote_main(MAIN, VERSION, DATE)
        self.assertTrue(promoted)

        twice, promoted_again = pc.promote_main(once, VERSION, DATE)

        self.assertFalse(promoted_again)
        self.assertEqual(twice, once)
        self.assertEqual(twice.count(f"## [{VERSION}]"), 1)

    def test_crlf_checkout_promotes_without_mixed_line_endings(self):
        text, promoted = pc.promote_main(CRLF_MAIN, VERSION, DATE)

        self.assertTrue(promoted)
        self.assertNotIn("\r\n\n", text)
        self.assertEqual(text.count("\n"), text.count("\r\n"))
        self.assertIn(f"## [Unreleased]\r\n\r\n## [{VERSION}] - {DATE}\r\n", text)


class SkillsChangelogTests(unittest.TestCase):
    def test_folds_unreleased_body_under_the_version_heading(self):
        text, promoted = pc.promote_skills(SKILLS, VERSION)

        self.assertTrue(promoted)
        self.assertIn(
            f"## Unreleased\n\n## {VERSION}\n\n- crossfade - a new skill note (#144)\n\n"
            "## 2026-11-30",
            text,
        )
        self.assertEqual(text.count("- crossfade - a new skill note (#144)"), 1)

    def test_leaves_file_untouched_when_unreleased_is_absent(self):
        text = "# Skills changelog\n\n## 2026-11-30\n\n- audio-core - note\n"
        promoted_text, promoted = pc.promote_skills(text, VERSION)

        self.assertFalse(promoted)
        self.assertEqual(promoted_text, text)

    def test_folding_twice_does_not_add_a_second_version_section(self):
        once, promoted = pc.promote_skills(SKILLS, VERSION)
        self.assertTrue(promoted)

        twice, promoted_again = pc.promote_skills(once, DATE)

        self.assertFalse(promoted_again)
        self.assertEqual(twice, once)
        self.assertEqual(twice.count(f"## {VERSION}"), 1)

    def test_an_empty_unreleased_section_is_left_alone(self):
        text = "# Skills changelog\n\n## Unreleased\n\n## 2026-11-30\n\n- audio-core - note\n"

        promoted_text, promoted = pc.promote_skills(text, VERSION)

        self.assertFalse(promoted)
        self.assertEqual(promoted_text, text)

    def test_folding_again_with_a_new_version_does_not_add_an_empty_section(self):
        once, promoted = pc.promote_skills(SKILLS, VERSION)
        self.assertTrue(promoted)

        twice, promoted_again = pc.promote_skills(once, "0.1.0-preview.7")

        self.assertFalse(promoted_again)
        self.assertEqual(twice, once)

    def test_crlf_skills_changelog_folds_without_mixed_line_endings(self):
        text, promoted = pc.promote_skills(CRLF_SKILLS, VERSION)

        self.assertTrue(promoted)
        self.assertNotIn("\r\n\n", text)
        self.assertEqual(text.count("\n"), text.count("\r\n"))
        self.assertIn(f"## Unreleased\r\n\r\n## {VERSION}\r\n", text)

    def test_crlf_skills_changelog_with_content_and_an_existing_version_is_untouched(self):
        text = (
            "# Skills changelog\r\n\r\n"
            "## Unreleased\r\n\r\n"
            "- a new note (#146)\r\n\r\n"
            f"## {VERSION}\r\n\r\n"
            "- an older note (#119)\r\n"
        )

        promoted_text, promoted = pc.promote_skills(text, VERSION)

        self.assertFalse(promoted)
        self.assertEqual(promoted_text, text)

    def test_crlf_skills_changelog_folding_twice_is_a_no_op(self):
        once, promoted = pc.promote_skills(CRLF_SKILLS, VERSION)
        self.assertTrue(promoted)

        twice, promoted_again = pc.promote_skills(once, DATE)

        self.assertFalse(promoted_again)
        self.assertEqual(twice, once)


class FilePromotionTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)

    def run_cli(self, *args):
        stdout = io.StringIO()
        with redirect_stdout(stdout):
            code = pc.main(list(args))
        return code, stdout.getvalue()

    def test_cli_writes_the_promoted_main_changelog(self):
        path = self.root / "CHANGELOG.md"
        path.write_text(MAIN, encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE)

        self.assertEqual(code, 0)
        self.assertIn(f"Promoted Unreleased -> {VERSION}", output)
        self.assertIn(f"## [{VERSION}] - {DATE}", path.read_text(encoding="utf-8"))

    def test_cli_folds_the_skills_changelog_under_the_version(self):
        path = self.root / "CHANGELOG.md"
        path.write_text(SKILLS, encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE, "--skills")

        self.assertEqual(code, 0)
        self.assertIn(f"Folded skills changelog Unreleased -> {VERSION}", output)
        self.assertIn(f"## {VERSION}", path.read_text(encoding="utf-8"))

    def test_cli_exits_zero_and_does_not_write_when_section_is_absent(self):
        path = self.root / "CHANGELOG.md"
        original = "# Changelog\n\n## [0.1.0-preview.5] - 2026-11-01\n"
        path.write_text(original, encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE)

        self.assertEqual(code, 0)
        self.assertIn("No ## [Unreleased] section found", output)
        self.assertEqual(path.read_text(encoding="utf-8"), original)

    def test_cli_retry_reports_the_existing_version_and_leaves_the_file_alone(self):
        path = self.root / "CHANGELOG.md"
        path.write_text(MAIN, encoding="utf-8")
        self.run_cli(str(path), "--version", VERSION, "--date", DATE)
        promoted = path.read_text(encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE)

        self.assertEqual(code, 0)
        self.assertIn(f"## [{VERSION}] already present", output)
        self.assertEqual(path.read_text(encoding="utf-8"), promoted)

    def test_cli_reports_an_existing_skills_version_without_writing(self):
        path = self.root / "CHANGELOG.md"
        original = (
            "# Skills changelog\n\n"
            "## Unreleased\n\n"
            f"## {VERSION}\n\n"
            "- an older note (#119)\n"
        )
        path.write_text(original, encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE, "--skills")

        self.assertEqual(code, 0)
        self.assertIn(f"## {VERSION} already present", output)
        self.assertEqual(path.read_text(encoding="utf-8"), original)

    def test_cli_reports_an_empty_skills_unreleased_without_writing(self):
        path = self.root / "CHANGELOG.md"
        original = "# Skills changelog\n\n## Unreleased\n\n## 2026-11-30\n\n- audio-core - note\n"
        path.write_text(original, encoding="utf-8")

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE, "--skills")

        self.assertEqual(code, 0)
        self.assertIn("No Unreleased entries", output)
        self.assertEqual(path.read_text(encoding="utf-8"), original)

    def test_cli_skills_promotion_tolerates_a_missing_file(self):
        path = self.root / "missing-skills-changelog.md"

        code, output = self.run_cli(str(path), "--version", VERSION, "--date", DATE, "--skills")

        self.assertEqual(code, 0)
        self.assertIn("not found", output)
        self.assertFalse(path.exists())

    def test_cli_rejects_skills_mode_without_a_version_argument(self):
        path = self.root / "CHANGELOG.md"
        path.write_text(SKILLS, encoding="utf-8")

        stderr = io.StringIO()
        with redirect_stderr(stderr), self.assertRaises(SystemExit) as raised:
            pc.main([str(path), "--date", DATE, "--skills"])

        self.assertEqual(raised.exception.code, 2)
        self.assertIn("--version is required", stderr.getvalue())

    def test_cli_preserves_a_crlf_changelog(self):
        path = self.root / "CHANGELOG.md"
        path.write_bytes(CRLF_MAIN.encode("utf-8"))

        code, _ = self.run_cli(str(path), "--version", VERSION, "--date", DATE)

        self.assertEqual(code, 0)
        text = path.read_bytes().decode("utf-8")
        self.assertNotIn("\r\n\n", text)
        self.assertEqual(text.count("\n"), text.count("\r\n"))

    def test_cli_keeps_an_lf_changelog_lf_on_every_platform(self):
        path = self.root / "CHANGELOG.md"
        path.write_bytes(MAIN.encode("utf-8"))

        code, _ = self.run_cli(str(path), "--version", VERSION, "--date", DATE)

        self.assertEqual(code, 0)
        self.assertNotIn("\r", path.read_bytes().decode("utf-8"))

    def test_cli_rejects_an_invalid_release_date_without_writing(self):
        path = self.root / "CHANGELOG.md"
        path.write_text(MAIN, encoding="utf-8")

        for bad in ("", "2026-12-3", "2026-02-30", "not-a-date"):
            with self.subTest(date=bad):
                stderr = io.StringIO()
                with redirect_stderr(stderr), self.assertRaises(SystemExit) as raised:
                    pc.main([str(path), "--version", VERSION, "--date", bad])

                self.assertEqual(raised.exception.code, 2)
                self.assertIn("YYYY-MM-DD", stderr.getvalue())
        self.assertEqual(path.read_text(encoding="utf-8"), MAIN)


if __name__ == "__main__":
    unittest.main()
