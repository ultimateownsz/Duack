"""Behavior tests for the workspace-hygiene checks in tools/plan_check.py
(stdlib only, no external deps): slice-row/tick drift, TODOS staleness,
the consumer-facing jargon scan, and the skill-frontmatter validator
gate."""

import os
import shutil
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

    def make_vnext(self, slice_md_text, status):
        base = self.root / "docs" / "plans" / "vnext"
        folder = base / "demo"
        folder.mkdir(parents=True)
        (folder / "slice.md").write_text(slice_md_text, encoding="utf-8")
        readme = base / "README.md"
        readme.parent.mkdir(parents=True, exist_ok=True)
        readme.write_text(
            "# index\n\n| Slice | Folder | Status | Notes |\n"
            "| --- | --- | --- | --- |\n"
            f"| X - Demo | [demo/](demo/) | {status} | note |\n",
            encoding="utf-8",
        )
        return readme

    def test_slice_row_drift_detected(self):
        self.make_vnext(
            "- [x] step one (#1)\n- [x] step two (#1)\n", "in progress"
        )
        plan_check.check_slice_rows(self.root)
        self.assertEqual(len(plan_check.PROBLEMS), 1)
        problem = plan_check.PROBLEMS[0]
        self.assertIn("demo", problem)
        self.assertIn("README.md", problem)
        self.assertIn("slice.md", problem)

    def test_slice_row_unticked_box_allows_in_progress(self):
        self.make_vnext(
            "- [x] step one (#1)\n- [ ] step two (#1)\n", "in progress"
        )
        plan_check.check_slice_rows(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

    def test_slice_row_all_ticked_landed_ok(self):
        self.make_vnext("- [x] step one (#1)\n", "landed")
        plan_check.check_slice_rows(self.root)
        self.assertEqual(plan_check.PROBLEMS, [])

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


if __name__ == "__main__":
    unittest.main()
