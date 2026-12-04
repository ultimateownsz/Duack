"""Behavior tests for tools/check_release_notes.py (stdlib only): the release
workflow must refuse notes that concatenated the whole history and notes for a
non-first release that lost the compare link the previous tag produces."""

import io
import sys
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

TOOLS = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOLS))

import check_release_notes as crn  # noqa: E402

TAG = "v0.1.0-preview.6"
PREVIOUS = "v0.1.0-preview.5"

NOTES = f"""## [0.1.0-preview.6] - 2026-12-03
[Compare {PREVIOUS}...{TAG}](https://github.com/ultimateownsz/Duack/compare/{PREVIOUS}...{TAG})

### General
#### Added
- A new thing.
"""

NO_COMPARE_LINK = f"""## [0.1.0-preview.6] - 2026-12-03

### General
#### Added
- A new thing.
"""

WHOLE_HISTORY = f"""## [0.1.0-preview.5] - 2026-11-01
[Compare v0.1.0-preview.4...{PREVIOUS}](https://github.com/ultimateownsz/Duack/compare/v0.1.0-preview.4...{PREVIOUS})

### General
#### Added
- An older thing.

## [0.1.0-preview.6] - 2026-12-03
[Compare {PREVIOUS}...{TAG}](https://github.com/ultimateownsz/Duack/compare/{PREVIOUS}...{TAG})

### General
#### Added
- A new thing.
"""


class CheckNotesTests(unittest.TestCase):
    def test_accepts_one_heading_with_the_previous_tag_compare_link(self):
        self.assertEqual(crn.check_notes(NOTES, TAG, previous=PREVIOUS), [])

    def test_rejects_more_than_one_version_heading(self):
        problems = crn.check_notes(WHOLE_HISTORY, TAG, previous=PREVIOUS)

        self.assertEqual(len(problems), 1)
        self.assertIn("one release heading", problems[0])

    def test_rejects_a_heading_that_names_a_different_tag(self):
        notes = NOTES.replace("## [0.1.0-preview.6]", "## [0.1.0-preview.5]")

        problems = crn.check_notes(notes, TAG, previous=PREVIOUS)

        self.assertEqual(len(problems), 1)
        self.assertIn("does not name", problems[0])
        self.assertIn(TAG, problems[0])

    def test_rejects_a_release_whose_compare_link_is_missing(self):
        problems = crn.check_notes(NO_COMPARE_LINK, TAG, previous=PREVIOUS)

        self.assertEqual(len(problems), 1)
        self.assertIn("compare link", problems[0])
        self.assertIn(f"{PREVIOUS}...{TAG}", problems[0])

    def test_rejects_an_unresolved_previous_tag_without_the_first_release_opt_in(self):
        problems = crn.check_notes(NO_COMPARE_LINK, TAG)

        self.assertEqual(len(problems), 1)
        self.assertIn("previous", problems[0])
        self.assertIn("--first-release", problems[0])

    def test_allows_the_projects_first_release_only_with_the_opt_in(self):
        self.assertEqual(
            crn.check_notes(NO_COMPARE_LINK, TAG, first_release=True), []
        )

    def test_first_release_opt_in_still_needs_exactly_one_heading(self):
        problems = crn.check_notes(WHOLE_HISTORY, TAG, first_release=True)

        self.assertEqual(len(problems), 1)
        self.assertIn("one release heading", problems[0])


class FileCheckTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)

    def run_cli(self, *args):
        stdout = io.StringIO()
        stderr = io.StringIO()
        with redirect_stdout(stdout), redirect_stderr(stderr):
            code = crn.main(list(args))
        return code, stdout.getvalue(), stderr.getvalue()

    def test_cli_accepts_valid_notes(self):
        path = self.root / "release-notes.md"
        path.write_text(NOTES, encoding="utf-8")

        code, output, stderr = self.run_cli(
            str(path), "--tag", TAG, "--previous", PREVIOUS
        )

        self.assertEqual(code, 0)
        self.assertIn(f"release notes OK for {TAG}", output)
        self.assertEqual(stderr, "")

    def test_cli_fails_and_explains_why_the_notes_are_refused(self):
        path = self.root / "release-notes.md"
        path.write_text(NO_COMPARE_LINK, encoding="utf-8")

        code, _, stderr = self.run_cli(str(path), "--tag", TAG)

        self.assertEqual(code, 1)
        self.assertIn("refusing to publish", stderr)
        self.assertIn("--first-release", stderr)


if __name__ == "__main__":
    unittest.main()
