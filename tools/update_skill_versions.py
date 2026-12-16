#!/usr/bin/env python3
"""Duack skills version-stamp updater.

Run from the repository root:

    python tools/update_skill_versions.py 0.1.0-preview.7
    python tools/update_skill_versions.py 0.1.0-preview.7 --dry-run

The version argument is optional: without it the tool reads the `<Version>`
from Directory.Build.props - the source the release workflow verifies against
the tag - so the restamp and the release gate never argue with a hand-typed
version.

Rewrites the "verified against" stamp in every duack-skills/*/SKILL.md to the
given version (full semver, prerelease suffix allowed): the `metadata.duack`
frontmatter field and both prose variants. The stamp means "the package
version these samples were verified against", so the restamp runs manually
after re-verifying the samples - it is bookkeeping, not verification, and
the workflow never restamps by itself (tools/release.ps1 owns
Directory.Build.props); what the release workflow runs is the gate form
below. duack-skills/CHANGELOG.md and duack-skills/MIGRATION.md
history entries are never touched.

The release gate, which the release workflow runs after the tag:

    python tools/update_skill_versions.py 0.1.0-preview.7 --check

--check writes nothing and exits 1 when any stamp does not match the version,
or when the release carries a "What breaks for consumers" changelog entry
without a matching MIGRATION.md section - a forgotten skills prep stops the
release instead of shipping a stale copy.

Behavior tests: tools/tests/test_update_skill_versions.py
(`python -m unittest discover -s tools/tests -t .`).
"""

import argparse
import logging
import re
import sys
from pathlib import Path

log = logging.getLogger("update_skill_versions")

VERSION_RE = re.compile(r"^\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?$")
PROPS_VERSION_RE = re.compile(r"<Version>(\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)</Version>")
FRONTMATTER_RE = re.compile(r"^(\s*duack:\s*)(\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)(\s*)$", re.M)
PARENS_RE = re.compile(r"samples were verified against \((\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)\)")
BARE_RE = re.compile(r"Verified against (\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)")


class StampError(Exception):
    pass


def update(root, version, dry_run=False):
    """Restamp every duack-skills/*/SKILL.md under root to `version`.

    Returns a list of (skill_name, old_version, new_version) tuples for the
    skills that were (or, on dry_run, would be) rewritten. Skills already at
    `version` are left untouched and not reported. Raises StampError on an
    invalid version, a missing frontmatter stamp, or a stamp that survives
    the rewrite.
    """
    if not VERSION_RE.match(version):
        raise StampError(f"Version '{version}' is not full semver (e.g. 0.1.0-preview.7).")

    skills_dir = Path(root) / "duack-skills"
    migration = skills_dir / "MIGRATION.md"
    if migration.exists() and not re.search(rf"^## {re.escape(version)}\b", migration.read_text(encoding="utf-8"), re.M):
        log.warning(
            "MIGRATION.md has no '## %s' section. If this release has breaking changes, "
            "add its pairs there before stamping; if not, ignore this warning.",
            version,
        )

    rewrites = []
    for path in sorted(skills_dir.glob("*/SKILL.md")):
        with path.open(encoding="utf-8", newline="") as f:
            text = f.read()
        match = FRONTMATTER_RE.search(text)
        if not match:
            raise StampError(f"{path} has no 'duack:' frontmatter stamp.")
        old = match.group(2)
        if old == version:
            continue

        new = FRONTMATTER_RE.sub(lambda m: m.group(1) + version + m.group(3), text)
        new = PARENS_RE.sub(f"samples were verified against ({version})", new)
        new = BARE_RE.sub(f"Verified against {version}", new)

        if old in new:
            raise StampError(f"{path}: a '{old}' stamp survived the rewrite; check its version mentions by hand.")
        if version not in new:
            raise StampError(f"{path}: stamp rewrite produced no '{version}' occurrence.")

        rewrites.append((path, new, path.parent.name, old))

    if not dry_run:
        for path, new, _, _ in rewrites:
            path.write_text(new, encoding="utf-8", newline="")
    return [(name, old, version) for _, _, name, old in rewrites]


def check_release(root, version):
    """Release-gate mode (--check): fail when the stamps do not match the
    version about to ship, or when the release carries a breaking change
    without a MIGRATION section. The stamp means 'the package version these
    samples were verified against', so the gate does not restamp by itself:
    a stale stamp blocks the release until release prep restamps it after
    the samples were re-verified (AGENTS.md's release rule).

    Returns the list of problems (empty when the release may ship).
    """
    problems = []
    skills_dir = Path(root) / "duack-skills"
    for path in sorted(skills_dir.glob("*/SKILL.md")):
        match = FRONTMATTER_RE.search(path.read_text(encoding="utf-8"))
        if not match:
            problems.append(f"{path.parent.name}: no 'duack:' frontmatter stamp")
        elif match.group(2) != version:
            problems.append(
                f"{path.parent.name}: stamp says {match.group(2)}, releasing {version}"
            )
    main_changelog = Path(root) / "CHANGELOG.md"
    if main_changelog.exists():
        unreleased = re.search(
            r"^## \[Unreleased\][ \t]*\r?\n(.*?)(?=^## |\Z)",
            main_changelog.read_text(encoding="utf-8"), re.M | re.S,
        )
        breaking = unreleased and "What breaks for consumers" in unreleased.group(1)
        migration = skills_dir / "MIGRATION.md"
        has_section = migration.exists() and re.search(
            rf"^## {re.escape(version)}\b", migration.read_text(encoding="utf-8"), re.M
        )
        if breaking and not has_section:
            problems.append(
                f"[Unreleased] carries a 'What breaks for consumers' entry but "
                f"MIGRATION.md has no '## {version}' section"
            )
    return problems


def props_version(root):
    """The version about to ship, from Directory.Build.props - the same
    source the release workflow verifies against the tag, so the gate and
    the restamp never argue with a hand-typed version."""
    props = Path(root) / "Directory.Build.props"
    if not props.exists():
        raise StampError(f"{props} is missing; the version cannot be derived.")
    match = PROPS_VERSION_RE.search(props.read_text(encoding="utf-8"))
    if not match:
        raise StampError(f"{props} has no <Version> the tool can read.")
    return match.group(1)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument(
        "version", nargs="?", default=None,
        help="target version, e.g. 0.1.0-preview.7 (default: the <Version> in "
             "Directory.Build.props)",
    )
    parser.add_argument("--dry-run", action="store_true", help="report without writing files")
    parser.add_argument(
        "--check", action="store_true",
        help="release gate: verify the stamps match the version and MIGRATION "
             "covers any breaking change; write nothing, exit 1 on a problem",
    )
    parser.add_argument(
        "--root", help="repository root (default: the tool's own repository)",
    )
    args = parser.parse_args(argv)

    logging.basicConfig(level=logging.INFO, format="%(levelname)s: %(message)s")
    root = Path(args.root).resolve() if args.root else Path(__file__).resolve().parents[1]
    try:
        version = args.version or props_version(root)
    except StampError as err:
        print(f"fail: {err}", file=sys.stderr)
        return 1
    if args.check:
        if args.dry_run:
            print("fail: --check and --dry-run are exclusive", file=sys.stderr)
            return 1
        problems = check_release(root, version)
        for problem in problems:
            print(f"fail: {problem}", file=sys.stderr)
        if problems:
            print(
                "fail: run tools/update_skill_versions.py "
                f"{version} after re-verifying the samples, then commit "
                "and re-tag",
                file=sys.stderr,
            )
            return 1
        print(f"pass: every skill stamp matches {version}.")
        return 0
    try:
        changed = update(root, version, dry_run=args.dry_run)
    except StampError as err:
        print(f"fail: {err}", file=sys.stderr)
        return 1

    for name, old, new in changed:
        print(f"{name}: {old} -> {new}")
    if not changed:
        print(f"Nothing to do: every skill already names {version}.")
    elif args.dry_run:
        print(f"[DryRun] {len(changed)} skill(s) would be restamped {version}. No files written.")
    else:
        print(f"Restamped {len(changed)} skill(s) to {version}.")
        print(f"Next: date duack-skills/CHANGELOG.md entries for {version}, then commit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
