"""Behavior tests for tools/normalize_release_notes.py (stdlib only): the

release body git-cliff renders must list each merged change once, group known
scopes into stable sections, and drop the per-scope heading sprawl."""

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

### Music

#### Added

- A music feature

### Playlists

#### Added

- A playlist feature

### MonoGame

#### Fixed

- A MonoGame fix

### WebAudio

#### Changed

- A WebAudio change

### Skills

#### Added

- A skill change

### Sample

#### Fixed

- A sample fix

### CI

#### Internal

- A CI change

### Tools

#### Internal

- A tool change
"""


def section(scope, change_type="Added", bullet="A change"):
    return f"### {scope}\n\n#### {change_type}\n\n- {bullet}\n"


class SectionMappingTests(unittest.TestCase):
    def test_uses_a_fixed_section_order(self):
        text, _ = nrn.normalize(NOTES)

        headings = [line for line in text.splitlines() if line.startswith("### ")]
        self.assertEqual(
            headings,
            [
                "### Features",
                "### Adapters",
                "### Samples",
                "### Docs",
                "### CI/CD",
                "### General",
            ],
        )

    def test_merges_feature_scopes_into_one_section(self):
        text, _ = nrn.normalize(NOTES)

        self.assertEqual(text.count("### Features"), 1)
        self.assertNotIn("### Music", text)
        self.assertNotIn("### Playlists", text)
        self.assertIn("- A music feature", text)
        self.assertIn("- A playlist feature", text)

    def test_merges_adapter_scopes_including_web_and_webaudio(self):
        text, _ = nrn.normalize(NOTES)

        self.assertEqual(text.count("### Adapters"), 1)
        self.assertNotIn("### MonoGame", text)
        self.assertNotIn("### WebAudio", text)
        self.assertIn("- A MonoGame fix", text)
        self.assertIn("- A WebAudio change", text)

    def test_maps_web_scope_to_adapters(self):
        text, _ = nrn.normalize(section("Web", "Fixed", "A web fix"))

        self.assertEqual(text.count("### Adapters"), 1)
        self.assertNotIn("### Web\n", text)
        self.assertIn("- A web fix", text)

    def test_combines_sample_and_samples(self):
        text, _ = nrn.normalize(NOTES + section("Samples", "Added", "A samples feature"))

        self.assertEqual(text.count("### Samples"), 1)
        self.assertNotIn("### Sample\n", text)
        self.assertIn("- A sample fix", text)
        self.assertIn("- A samples feature", text)

    def test_maps_docs_scopes(self):
        text, _ = nrn.normalize(NOTES + section("Changelog", "Fixed", "A changelog fix"))

        self.assertEqual(text.count("### Docs"), 1)
        self.assertIn("- A skill change", text)
        self.assertIn("- A changelog fix", text)

    def test_maps_ci_and_release_scopes_to_ci_cd(self):
        text, _ = nrn.normalize(NOTES + section("Release", "Fixed", "A release fix"))

        self.assertEqual(text.count("### CI/CD"), 1)
        self.assertIn("- A CI change", text)
        self.assertIn("- A release fix", text)

    def test_unknown_scope_falls_into_general(self):
        text, _ = nrn.normalize(section("Mystery", "Added", "An unknown change"))

        self.assertEqual(text.count("### General"), 1)
        self.assertIn("- An unknown change", text)
        self.assertNotIn("### Mystery", text)

    def test_maps_known_scopes_case_insensitively(self):
        text, _ = nrn.normalize(
            section("Ci", "Internal", "A CI change")
            + section("Net8", "Added", "A net8 feature")
            + section("Webaudio", "Changed", "A web change")
            + section("Mono game", "Fixed", "A mono fix")
        )

        self.assertEqual(text.count("### CI/CD"), 1)
        self.assertEqual(text.count("### Adapters"), 1)
        self.assertNotIn("### Ci", text)
        self.assertNotIn("### Net8", text)
        self.assertNotIn("### Webaudio", text)
        self.assertNotIn("### Mono game", text)

    def test_orders_types_added_changed_fixed_internal(self):
        text, _ = nrn.normalize(
            section("Music", "Fixed", "A music fix")
            + section("Music", "Internal", "A music internal")
            + section("Music", "Changed", "A music change")
            + section("Music", "Added", "A music addition")
        )

        positions = [
            text.index("#### Added"),
            text.index("#### Changed"),
            text.index("#### Fixed"),
            text.index("#### Internal"),
        ]
        self.assertEqual(positions, sorted(positions))

    def test_preserves_the_release_heading_and_compare_link(self):
        text, _ = nrn.normalize(NOTES)

        self.assertTrue(text.startswith("## [0.1.0-preview.6] - 2026-12-04\n"))
        self.assertIn("[Compare v0.1.0-preview.5...v0.1.0-preview.6]", text)


class DedupeTests(unittest.TestCase):
    def test_drops_the_ref_less_twin_of_a_referenced_bullet(self):
        text, stats = nrn.normalize(NOTES)

        self.assertEqual(text.count("Generate per-release notes"), 0)

        merged = (
            "### Release\n\n#### Internal\n\n"
            "- Generate per-release notes from the tagged delta\n"
            "- Generate per-release notes from the tagged delta (#145)\n\n"
            "### CI\n\n#### Internal\n\n"
            "- Generate per-release notes from the tagged delta\n"
        )
        text, stats = nrn.normalize(merged)

        self.assertEqual(text.count("Generate per-release notes"), 1)
        self.assertIn("- Generate per-release notes from the tagged delta (#145)", text)
        self.assertEqual(stats["duplicates_removed"], 2)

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

    def test_does_not_dedupe_across_categories(self):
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

    def test_dedupes_after_sections_merge(self):
        run = (
            "### Music\n\n#### Added\n\n- Shared feature\n\n"
            "### Playlists\n\n#### Added\n\n- Shared feature\n"
        )

        text, stats = nrn.normalize(run)

        self.assertEqual(text.count("- Shared feature"), 1)
        self.assertEqual(stats["duplicates_removed"], 1)


class IdempotencyTests(unittest.TestCase):
    def test_is_idempotent(self):
        once, first = nrn.normalize(NOTES)
        twice, second = nrn.normalize(once)

        self.assertEqual(twice, once)
        self.assertGreater(first["sections_merged"], 0)
        self.assertEqual(second["sections_merged"], 0)
        self.assertEqual(second["duplicates_removed"], 0)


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
        self.assertIn("Mapped 8 scope headings into 6 sections", output)
        self.assertEqual(
            path.read_text(encoding="utf-8").count("### Features"), 1
        )

    def test_cli_says_when_there_is_nothing_to_do(self):
        path = self.root / "release-notes.md"
        clean = (
            "## [0.1.0-preview.6] - 2026-12-04\n\n"
            "### Features\n\n#### Added\n\n- One note\n"
        )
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
