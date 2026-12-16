"""Behavior tests for the duack-skills version-stamp updater in
tools/update_skill_versions.py (stdlib only): the three stamp patterns,
the migration-notes warning, and the failure gates."""

import io
import sys
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import update_skill_versions as usv  # noqa: E402


CURRENT = "0.1.0-preview.6"
TARGET = "0.1.0-preview.7"

SKILL = """---
name: {name}
description: "skill"
metadata:
  duack: {version}
  packages:
    - Duack
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against ({version}). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack
"""

BARE_STATUS = "\n**Status**: preview. Verified against {version} (see CHANGELOG for the current\n"


class StampUpdaterTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)

    def skill(self, name, version=CURRENT, bare=False):
        d = self.root / "duack-skills" / name
        d.mkdir(parents=True, exist_ok=True)
        text = SKILL.format(name=name, version=version)
        if bare:
            text += BARE_STATUS.format(version=version)
        (d / "SKILL.md").write_text(text, encoding="utf-8")
        return d / "SKILL.md"

    def migration(self, version=None):
        p = self.root / "duack-skills" / "MIGRATION.md"
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(
            "# Migration notes\n\n"
            + (f"## {version} (unreleased)\n\n| Before | After |\n" if version else ""),
            encoding="utf-8",
        )
        return p

    def test_rewrites_frontmatter_and_parens_prose(self):
        path = self.skill("buses")
        self.migration(TARGET)
        usv.update(self.root, TARGET)
        text = path.read_text(encoding="utf-8")
        self.assertIn(f"duack: {TARGET}", text)
        self.assertIn(f"samples were verified against ({TARGET})", text)
        self.assertNotIn(CURRENT, text)

    def test_rewrites_bare_status_variant(self):
        path = self.skill("audio-core", bare=True)
        self.migration(TARGET)
        usv.update(self.root, TARGET)
        text = path.read_text(encoding="utf-8")
        self.assertIn(f"Verified against {TARGET} (", text)
        self.assertNotIn(CURRENT, text)

    def test_missing_frontmatter_stamp_fails(self):
        path = self.skill("buses")
        path.write_text("---\nname: buses\n---\nno stamp\n", encoding="utf-8")
        self.migration(TARGET)
        with self.assertRaises(usv.StampError):
            usv.update(self.root, TARGET)

    def test_surviving_stamp_fails(self):
        self.skill("buses")
        self.migration(TARGET)
        other = self.root / "duack-skills" / "other" / "SKILL.md"
        other.parent.mkdir(parents=True)
        other.write_text(
            SKILL.format(name="other", version=CURRENT) + f"\nfootnote mentions {CURRENT} elsewhere\n",
            encoding="utf-8",
        )
        with self.assertRaises(usv.StampError):
            usv.update(self.root, TARGET)

    def test_failed_run_leaves_every_file_untouched(self):
        clean = self.skill("a-skill")
        self.migration(TARGET)
        stray = self.skill("z-skill")
        stray.write_text(
            SKILL.format(name="z-skill", version=CURRENT) + f"\nfootnote mentions {CURRENT} elsewhere\n",
            encoding="utf-8",
        )
        clean_before = clean.read_text(encoding="utf-8")
        stray_before = stray.read_text(encoding="utf-8")
        with self.assertRaises(usv.StampError):
            usv.update(self.root, TARGET)
        self.assertEqual(clean.read_text(encoding="utf-8"), clean_before)
        self.assertEqual(stray.read_text(encoding="utf-8"), stray_before)

    def test_rewrite_preserves_crlf_line_endings(self):
        path = self.skill("buses")
        self.migration(TARGET)
        path.write_bytes(path.read_text(encoding="utf-8").replace("\n", "\r\n").encode("utf-8"))
        usv.update(self.root, TARGET)
        text = path.read_bytes().decode("utf-8")
        self.assertIn(f"duack: {TARGET}\r\n", text)
        self.assertNotRegex(text, r"(?<!\r)\n")  # no LF-only line endings remain

    def test_already_current_is_idempotent(self):
        path = self.skill("buses", version=TARGET)
        self.migration(TARGET)
        before = path.read_text(encoding="utf-8")
        result = usv.update(self.root, TARGET)
        self.assertEqual(result, [])
        self.assertEqual(path.read_text(encoding="utf-8"), before)

    def test_migration_warning_when_section_missing(self):
        self.skill("buses")
        self.migration("0.1.0-preview.5")
        with self.assertLogs("update_skill_versions", level="WARNING"):
            usv.update(self.root, TARGET)

    def test_no_migration_warning_when_section_present(self):
        self.skill("buses")
        self.migration(TARGET)
        usv.update(self.root, TARGET)  # must not raise: no warning was logged

    def test_missing_migration_file_is_not_a_warning(self):
        self.skill("buses")
        with self.assertNoLogs("update_skill_versions", level="WARNING"):
            usv.update(self.root, TARGET)

    def test_invalid_version_fails_before_any_write(self):
        path = self.skill("buses")
        self.migration(TARGET)
        for bad in ("0.1.0-", "0.1", "preview.7", "0.1.0-preview.7 beta"):
            with self.assertRaises(usv.StampError):
                usv.update(self.root, bad)
        self.assertIn(CURRENT, path.read_text(encoding="utf-8"))

    def test_reports_old_to_new(self):
        self.skill("buses")
        self.skill("spatial")
        self.migration(TARGET)
        result = usv.update(self.root, TARGET)
        self.assertEqual(sorted((name, old) for name, old, _ in result), [("buses", CURRENT), ("spatial", CURRENT)])

    def test_dry_run_leaves_files_untouched(self):
        path = self.skill("buses")
        self.migration(TARGET)
        before = path.read_text(encoding="utf-8")
        result = usv.update(self.root, TARGET, dry_run=True)
        self.assertEqual(len(result), 1)
        self.assertEqual(path.read_text(encoding="utf-8"), before)

    def changelog_unreleased(self, body=""):
        p = self.root / "CHANGELOG.md"
        p.write_text("# Changelog\n\n## [Unreleased]\n\n" + body + "\n", encoding="utf-8")
        return p

    def test_check_passes_when_all_stamps_match(self):
        self.skill("demo", version=TARGET)
        self.assertEqual(usv.check_release(self.root, TARGET), [])

    def test_check_flags_a_stale_stamp(self):
        self.skill("demo", version=CURRENT)
        problems = usv.check_release(self.root, TARGET)
        self.assertEqual(len(problems), 1)
        self.assertIn("demo", problems[0])
        self.assertIn(CURRENT, problems[0])
        self.assertIn(TARGET, problems[0])

    def test_check_flags_breaking_change_without_migration_section(self):
        self.skill("demo", version=TARGET)
        self.changelog_unreleased(
            "- **Breaking: gone.** What breaks for consumers: everything.\n"
        )
        problems = usv.check_release(self.root, TARGET)
        self.assertEqual(len(problems), 1)
        self.assertIn("MIGRATION.md", problems[0])

    def test_check_passes_breaking_change_with_migration_section(self):
        self.skill("demo", version=TARGET)
        self.migration(version=TARGET)
        self.changelog_unreleased(
            "- **Breaking: gone.** What breaks for consumers: everything.\n"
        )
        self.assertEqual(usv.check_release(self.root, TARGET), [])

    def test_check_passes_without_breaking_entry(self):
        self.skill("demo", version=TARGET)
        self.changelog_unreleased("- A normal fix. (#1)\n")
        self.assertEqual(usv.check_release(self.root, TARGET), [])

    def test_main_check_exits_nonzero_on_stale_stamp(self):
        self.skill("demo", version=CURRENT)
        with redirect_stdout(io.StringIO()), redirect_stderr(io.StringIO()):
            code = usv.main([TARGET, "--check", "--root", str(self.root)])
        self.assertEqual(code, 1)

    def test_main_check_exits_zero_when_current(self):
        self.skill("demo", version=TARGET)
        with redirect_stdout(io.StringIO()), redirect_stderr(io.StringIO()):
            code = usv.main([TARGET, "--check", "--root", str(self.root)])
        self.assertEqual(code, 0)

    def props(self, version=TARGET):
        (self.root / "Directory.Build.props").write_text(
            '<Project>\n  <Version>' + version + '</Version>\n</Project>\n',
            encoding="utf-8",
        )

    def test_version_defaults_to_the_props_version(self):
        self.props()
        self.skill("demo", version=TARGET)
        with redirect_stdout(io.StringIO()), redirect_stderr(io.StringIO()):
            code = usv.main(["--check", "--root", str(self.root)])
        self.assertEqual(code, 0)

    def test_props_version_drives_the_gate(self):
        self.props(version=TARGET)
        self.skill("demo", version=CURRENT)
        with redirect_stdout(io.StringIO()), redirect_stderr(io.StringIO()):
            code = usv.main(["--check", "--root", str(self.root)])
        self.assertEqual(code, 1)

    def test_restamp_without_version_reads_props(self):
        self.props()
        path = self.skill("demo", version=CURRENT)
        with redirect_stdout(io.StringIO()):
            usv.main(["--root", str(self.root)])
        self.assertIn(TARGET, path.read_text(encoding="utf-8"))

    def test_missing_props_fails_the_derived_version(self):
        self.skill("demo", version=TARGET)
        with redirect_stdout(io.StringIO()), redirect_stderr(io.StringIO()):
            code = usv.main(["--check", "--root", str(self.root)])
        self.assertEqual(code, 1)


if __name__ == "__main__":
    unittest.main()
