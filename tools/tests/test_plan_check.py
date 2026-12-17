"""Behavior tests for the workspace-hygiene checks in tools/plan_check.py
(stdlib only, no external deps): slice-row/tick drift, TODOS staleness,
the consumer-facing jargon scan, the skill-frontmatter validator gate,
the shipped-notes ledger, and the changelog-section ban."""

import os
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import plan_check  # noqa: E402


class HygieneCheckTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def test_todos_item_with_ticked_plan_box_flagged(self):
        todos = self.root / "design"
        todos.mkdir()
        (todos / "TODOS.md").write_text(
            "# Small one-offs\n\n- [ ] a landed item (#25)\n", encoding="utf-8"
        )
        phase = self.root / "plan" / "01-demo"
        phase.mkdir(parents=True)
        (phase / "phase-01-demo.md").write_text(
            "- [x] step (#25)\n", encoding="utf-8"
        )
        plan_check.check_todos(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("TODOS.md", plan_check.PROBLEMS[0])
        self.assertIn("#25", plan_check.PROBLEMS[0])

    def test_todos_item_with_open_plan_box_ok(self):
        todos = self.root / "design"
        todos.mkdir()
        (todos / "TODOS.md").write_text(
            "# Small one-offs\n\n- [ ] an open item (#25)\n", encoding="utf-8"
        )
        phase = self.root / "plan" / "01-demo"
        phase.mkdir(parents=True)
        (phase / "phase-01-demo.md").write_text(
            "- [ ] step (#25)\n", encoding="utf-8"
        )
        plan_check.check_todos(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def write_jargon_surface(self, changelog_text):
        self.root.mkdir(parents=True, exist_ok=True)
        (self.root / "CHANGELOG.md").write_text(changelog_text, encoding="utf-8")

    def test_jargon_detects_slice_word_in_prose(self):
        self.write_jargon_surface("## [Unreleased]\n\nSlice F's readback landed.\n")
        plan_check.check_jargon(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("CHANGELOG.md", plan_check.PROBLEMS[0])

    def test_jargon_detects_slice_letter_identifier(self):
        self.write_jargon_surface("## [Unreleased]\n\nThe slice D work stays dormant.\n")
        plan_check.check_jargon(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)

    def test_jargon_detects_phase_number_identifier(self):
        self.write_jargon_surface("## [Unreleased]\n\nThe phase-01 doc landed.\n")
        plan_check.check_jargon(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)

    def test_jargon_ignores_code_spans_and_fences(self):
        self.write_jargon_surface(
            "## [Unreleased]\n\n"
            "The `## 9. Slice Z - Fake` example and `phase-01-vnext-slices.md`\n"
            "stayed inside code, where identifiers are named, not used.\n"
        )
        plan_check.check_jargon(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_jargon_clean_prose_ok(self):
        self.write_jargon_surface(
            "## [Unreleased]\n\nThe bus table landed; fade phase boundaries\n"
            "behave as before.\n"
        )
        plan_check.check_jargon(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_jargon_scans_skills_and_readme(self):
        (self.root / "README.md").write_text(
            "Use the slice workspace.\n", encoding="utf-8"
        )
        skills = self.root / "duack-skills" / "topic"
        skills.mkdir(parents=True)
        (skills / "SKILL.md").write_text(
            "The slice convention applies.\n", encoding="utf-8"
        )
        plan_check.check_jargon(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 2)

class SkillFrontmatterTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []
        self.saved_names = plan_check.SKILL_VALIDATOR_NAMES
        skill = self.root / "duack-skills" / "demo"
        skill.mkdir(parents=True)
        (skill / "SKILL.md").write_text(
            "---\nname: demo\ndescription: a demo skill\n---\n\nbody\n",
            encoding="utf-8",
        )

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems
        plan_check.SKILL_VALIDATOR_NAMES = self.saved_names

    def run_check(self, returncode, output=""):
        proc = mock.Mock(returncode=returncode, stdout=output, stderr="")
        with mock.patch.object(plan_check.shutil, "which", return_value="agentskills"), \
                mock.patch.object(plan_check.subprocess, "run", return_value=proc):
            plan_check.check_skill_frontmatter(self.root)

    def test_validator_absent_skips_cleanly(self):
        with mock.patch.object(plan_check.shutil, "which", return_value=None):
            plan_check.check_skill_frontmatter(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_valid_skill_reports_nothing(self):
        self.run_check(0)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_invalid_skill_flagged_with_skill_path(self):
        self.run_check(1, "Validation failed for duack-skills/demo:\n  - Bad YAML")
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("duack-skills" + os.sep + "demo", plan_check.PROBLEMS[0])
        self.assertIn("Bad YAML", plan_check.PROBLEMS[0])

    def test_validator_output_empty_still_flagged(self):
        self.run_check(1, "")
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("exit 1", plan_check.PROBLEMS[0])

class SkillFrontmatterIntegrationTests(unittest.TestCase):
    """The real validator, no mocks: pins the actual CLI argument shape
    (`<exe> validate <skill-dir>`) and the real parse of real
    frontmatter, which the mocked tests above cannot. Skipped when no
    validator is installed, mirroring the gate's own soft design;
    docs-check installs it, so CI always exercises these."""

    def setUp(self):
        self.exe = next(
            (n for n in plan_check.SKILL_VALIDATOR_NAMES if shutil.which(n)), None
        )
        if self.exe is None:
            self.skipTest("no agent-skills validator on PATH")
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def repo_root(self):
        return Path(__file__).resolve().parents[2]

    def test_real_validator_accepts_the_checked_in_skills(self):
        plan_check.check_skill_frontmatter(self.repo_root())
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_real_validator_rejects_broken_frontmatter(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        bad = root / "duack-skills" / "bad"
        bad.mkdir(parents=True)
        (bad / "SKILL.md").write_text(
            "---\n"
            "name: bad\n"
            "description: unquoted core: label breaks the YAML parser\n"
            "---\n\nbody\n",
            encoding="utf-8",
        )
        plan_check.check_skill_frontmatter(root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("duack-skills", plan_check.PROBLEMS[0])


class ChangelogHeadingTests(unittest.TestCase):
    def setUp(self):
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def test_duplicate_category_heading_flagged(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        (root / "CHANGELOG.md").write_text(
            "# Changelog\n\n## [Unreleased]\n\n### Fixed\n\n- a (#1)\n\n"
            "### Fixed\n\n- b (#2)\n",
            encoding="utf-8",
        )
        plan_check.check_changelog_headings(root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("### Fixed", plan_check.PROBLEMS[0])
        self.assertIn("[Unreleased]", plan_check.PROBLEMS[0])

    def test_distinct_categories_and_later_sections_ok(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        (root / "CHANGELOG.md").write_text(
            "# Changelog\n\n## [Unreleased]\n\n### Added\n\n- a (#1)\n\n"
            "### Fixed\n\n- b (#2)\n\n"
            "## [0.1.0-preview.6] - 2026-12-04\n\n### Fixed\n\n### Fixed\n\n"
            "- historical shape stays\n",
            encoding="utf-8",
        )
        plan_check.check_changelog_headings(root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_fenced_heading_is_not_a_category(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name)
        (root / "CHANGELOG.md").write_text(
            "# Changelog\n\n## [Unreleased]\n\n### Fixed\n\n- a (#1)\n\n"
            "A quoted format example:\n\n"
            "```\n"
            "## [Unreleased]\n\n"
            "### Fixed\n"
            "```\n\n"
            "### Added\n\n- b (#2)\n",
            encoding="utf-8",
        )
        plan_check.check_changelog_headings(root)
        self.assertEqual(plan_check.PROBLEMS, [])


class ShippedNotesLedgerTests(unittest.TestCase):
    """The ledger gate: a ticked box in a live (not Landed) phase doc
    must carry its '## Shipped notes' line citing the box's issue
    number, in the same doc. Landed initiatives are frozen history."""

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def write_index(self, doc, status):
        plan = self.root / "plan"
        plan.mkdir(parents=True, exist_ok=True)
        (plan / "plan.md").write_text(
            "| Initiative | Phase | Doc | Status |\n"
            "|---|---|---|---|\n"
            f"| 01-demo | 01 | {doc} | {status} |\n",
            encoding="utf-8",
        )

    def write_phase(self, body, name="plan/01-demo/phase-01-demo.md"):
        p = self.root / name
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(body, encoding="utf-8")
        return p

    def test_ticked_box_without_section_flagged(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase("## Work\n\n- [x] a step (#25)\n")
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("#25", plan_check.PROBLEMS[0])
        self.assertIn("Shipped notes", plan_check.PROBLEMS[0])

    def test_ticked_box_without_its_line_flagged(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [x] a step (#25)\n- [x] another (#26)\n\n"
            "## Shipped notes\n\n- Added a thing (#25)\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("#26", plan_check.PROBLEMS[0])
        self.assertIn("Shipped notes", plan_check.PROBLEMS[0])

    def test_ledger_line_citing_the_box_passes(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [x] a step (#25)\n\n"
            "## Shipped notes\n\n- Added a thing (#25)\n\n"
            "## Decisions and gotchas\n\n- (none yet)\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_internal_marker_line_passes(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [x] a step (#25)\n\n"
            "## Shipped notes\n\n- internal (#25)\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_landed_phase_is_frozen_history(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "Landed")
        self.write_phase("## Work\n\n- [x] a step (#25)\n")
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_unticked_boxes_need_nothing(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "Not started")
        self.write_phase("## Work\n\n- [ ] a step (#25)\n")
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_line_after_the_next_heading_is_not_ledger(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [x] a step (#25)\n\n"
            "## Shipped notes\n\n- (none yet)\n\n"
            "## Decisions and gotchas\n\n- cites (#25) but is not a ledger\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)

    def test_ticked_box_without_issue_number_flagged(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase("## Work\n\n- [x] a step with no issue number\n")
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("issue number", plan_check.PROBLEMS[0])

    def test_fenced_ticked_example_is_exempt(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [ ] a live step (#25)\n\n"
            "A quoted convention:\n\n```\n- [x] done thing (#77)\n```\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_fenced_fake_section_does_not_count(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n- [x] a step (#25)\n\n"
            "A quoted shape:\n\n```\n## Shipped notes\n```\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("no '## Shipped notes' section", plan_check.PROBLEMS[0])

    def test_wrapped_box_joined_before_matching(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n"
            "- [x] a step whose text wraps onto the next line\n"
            "  and carries the number there (#25)\n\n"
            "## Shipped notes\n\n- Added a thing (#25)\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_wrapped_box_without_its_line_flagged(self):
        self.write_index("plan/01-demo/phase-01-demo.md", "In progress")
        self.write_phase(
            "## Work\n\n"
            "- [x] a step whose text wraps onto the next line\n"
            "  and carries the number there (#25)\n\n"
            "## Shipped notes\n\n- (none yet)\n"
        )
        plan_check.check_shipped_notes(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("#25", plan_check.PROBLEMS[0])


class ChangelogSectionBanTests(unittest.TestCase):
    """Plan and design docs carry no private changelog sections:
    CHANGELOG.md is the only changelog, compiled from the ledgers."""

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def write_doc(self, rel, text):
        p = self.root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8")

    def test_changelog_heading_in_plan_doc_flagged(self):
        self.write_doc("plan/01-demo/phase-01-demo.md", "## Changelog\n\n- a\n")
        plan_check.check_no_changelog_sections(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("only changelog", plan_check.PROBLEMS[0])

    def test_changelog_heading_in_design_doc_flagged(self):
        self.write_doc("design/notes.md", "# Notes\n\n# Changelog\n\n- a\n")
        plan_check.check_no_changelog_sections(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("design", plan_check.PROBLEMS[0])

    def test_prose_mentioning_the_word_is_not_a_section(self):
        self.write_doc(
            "plan/01-demo/phase-01-demo.md",
            "## Shipped notes\n\nThis is not a changelog: no headings.\n",
        )
        plan_check.check_no_changelog_sections(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_fenced_format_example_is_exempt(self):
        self.write_doc(
            "design/notes.md",
            "A quoted shape:\n\n```\n## Changelog\n```\n",
        )
        plan_check.check_no_changelog_sections(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_templates_are_exempt(self):
        self.write_doc("plan/_templates/phase.md", "## Changelog\n\n- a\n")
        plan_check.check_no_changelog_sections(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])


class SkillSyncTests(unittest.TestCase):
    def setUp(self):
        self.saved_problems = plan_check.PROBLEMS
        plan_check.PROBLEMS = []
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self._git("init", "-b", "main")
        self._git("config", "user.email", "test@example.com")
        self._git("config", "user.name", "test")
        self.skill_changelog("- audio-core - baseline (#1)\n")
        self._git("add", "-A")
        self._git("commit", "-m", "base")

    def tearDown(self):
        plan_check.PROBLEMS = self.saved_problems

    def _git(self, *args):
        subprocess.run(
            ["git", *args], cwd=self.root, check=True, capture_output=True, text=True
        )

    def skill_changelog(self, unreleased_body):
        p = self.root / "duack-skills" / "CHANGELOG.md"
        p.parent.mkdir(exist_ok=True)
        p.write_text(
            "# Skills changelog\n\n## Unreleased\n\n"
            + unreleased_body
            + "\n## 2026-01-01\n\n- audio-core - dated line (#1)\n",
            encoding="utf-8",
        )
        return p

    def main_changelog(self, unreleased_body):
        p = self.root / "CHANGELOG.md"
        p.write_text(
            "# Changelog\n\n## [Unreleased]\n\n" + unreleased_body + "\n",
            encoding="utf-8",
        )
        return p

    def changed_skill(self, name="audio-core"):
        self._git("checkout", "-B", "work")
        p = self.root / "duack-skills" / name / "SKILL.md"
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text("# skill\n", encoding="utf-8")
        self._git("add", "-A")
        self._git("commit", "-m", "change skill")

    def restamped_skill(self, name="audio-core"):
        p = self.root / "duack-skills" / name / "SKILL.md"
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(
            "---\nname: x\n---\n\n"
            "duack: 0.1.0-preview.6\n\n"
            "samples were verified against (0.1.0-preview.6)\n"
            "Verified against 0.1.0-preview.6\n",
            encoding="utf-8",
        )
        self._git("add", "-A")
        self._git("commit", "-m", "base skill")
        self._git("checkout", "-B", "work")
        p.write_text(
            "---\nname: x\n---\n\n"
            "duack: 0.1.0-preview.7\n\n"
            "samples were verified against (0.1.0-preview.7)\n"
            "Verified against 0.1.0-preview.7\n",
            encoding="utf-8",
        )
        self._git("add", "-A")
        self._git("commit", "-m", "restamp skill")

    def changed_src(self, line="+ public int Count() => 1;"):
        self._git("checkout", "-B", "work")
        p = self.root / "src" / "Duack" / "Demo.cs"
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text("class Demo {\n}\n", encoding="utf-8")
        self._git("add", "-A")
        self._git("commit", "-m", "base src")
        p.write_text("class Demo {\n" + line[1:] + "\n}\n", encoding="utf-8")
        self._git("add", "-A")
        self._git("commit", "-m", "change src")

    def test_changed_skill_without_changelog_line_flagged(self):
        self.changed_skill("crossfade")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("crossfade", plan_check.PROBLEMS[0])
        self.assertIn("Unreleased", plan_check.PROBLEMS[0])

    def test_changed_skill_with_changelog_line_passes(self):
        self.changed_skill("crossfade")
        self.skill_changelog("- crossfade - browser/WASM UI pitfalls (#2)\n")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_public_api_change_without_skills_touch_flagged(self):
        self.changed_src()
        self.main_changelog("- A fix. (#2)\n")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("public API", plan_check.PROBLEMS[0])
        self.assertIn("duack-skills", plan_check.PROBLEMS[0])

    def test_public_api_change_with_stated_escape_passes(self):
        self.changed_src()
        self.main_changelog("- A fix. no duack-skills change: behavior-only sample. (#2)\n")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_public_api_change_with_skills_touch_passes(self):
        self.changed_src()
        self.changed_skill()
        self.skill_changelog("- audio-core - documents Count (#2)\n")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_private_body_change_needs_nothing(self):
        self.changed_src("+ count += 1;")
        self.main_changelog("- A fix. (#2)\n")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_no_base_skips_silently(self):
        self.changed_skill()
        plan_check.check_skill_sync(self.root, base=None)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_stamp_only_restamp_needs_no_changelog_line(self):
        self.restamped_skill("ducking")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_stamp_plus_content_change_still_needs_a_line(self):
        self.restamped_skill("ducking")
        p = self.root / "duack-skills" / "ducking" / "SKILL.md"
        p.write_text(
            p.read_text(encoding="utf-8") + "\nA new gotcha section.\n",
            encoding="utf-8",
        )
        self._git("add", "-A")
        self._git("commit", "-m", "content too")
        plan_check.check_skill_sync(self.root, base="main")
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        self.assertIn("ducking", plan_check.PROBLEMS[0])


if __name__ == "__main__":
    unittest.main()
