#!/usr/bin/env python3
"""Duack skills version-stamp updater.

Run from the repository root:

    python tools/update_skill_versions.py 0.1.0-preview.7
    python tools/update_skill_versions.py 0.1.0-preview.7 --dry-run

Rewrites the "verified against" stamp in every duack-skills/skills/*/SKILL.md to the
given version (full semver, prerelease suffix allowed): the `metadata.duack`
frontmatter field and both prose variants. It also rewrites the `version`
fields of the agent-plugin manifests (duack-skills/.claude-plugin,
duack-skills/.cursor-plugin, duack-skills/.antigravity-plugin, and the root
.claude-plugin/.cursor-plugin marketplace files), so the whole tree names the
same package version. The stamp means "the package
version these samples were verified against", so this runs manually after
re-verifying the samples - it is bookkeeping, not verification, and it is
never wired into the release workflow (tools/release.ps1 owns
Directory.Build.props). duack-skills/CHANGELOG.md and duack-skills/MIGRATION.md
history entries are never touched.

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
FRONTMATTER_RE = re.compile(r"^(\s*duack:\s*)(\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)(\s*)$", re.M)
PARENS_RE = re.compile(r"samples were verified against \((\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)\)")
BARE_RE = re.compile(r"Verified against (\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)")
JSON_VERSION_RE = re.compile(r'"version":\s*"(\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?)"')

PLUGIN_MANIFESTS = (
    "duack-skills/.claude-plugin/plugin.json",
    "duack-skills/.cursor-plugin/plugin.json",
    "duack-skills/.antigravity-plugin/plugin.json",
    ".claude-plugin/marketplace.json",
    ".cursor-plugin/marketplace.json",
)


class StampError(Exception):
    pass


def update(root, version, dry_run=False):
    """Restamp every duack-skills/skills/*/SKILL.md and every present
    agent-plugin manifest under root to `version`.

    Returns a list of (name, old_version, new_version) tuples for the
    skills and manifests that were (or, on dry_run, would be) rewritten;
    a manifest is named by its repo-relative posix path. Skills already at
    `version` are left untouched and not reported. Raises StampError on an
    invalid version, a missing frontmatter or manifest version, or a
    stamp that survives the rewrite. No file is written unless every
    rewrite succeeds.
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
    for path in sorted(skills_dir.rglob("SKILL.md")):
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

    for relpath in PLUGIN_MANIFESTS:
        path = Path(root) / relpath
        if not path.exists():
            continue
        with path.open(encoding="utf-8", newline="") as f:
            text = f.read()
        matches = JSON_VERSION_RE.findall(text)
        if not matches:
            raise StampError(f"{path} has no plugin 'version' field.")
        if all(m == version for m in matches):
            continue
        new = JSON_VERSION_RE.sub(f'"version": "{version}"', text)
        if any(m in new for m in set(matches) if m != version):
            raise StampError(f"{path}: a version stamp survived the rewrite; check it by hand.")
        rewrites.append((path, new, Path(relpath).as_posix(), matches[0]))

    if not dry_run:
        for path, new, _, _ in rewrites:
            path.write_text(new, encoding="utf-8", newline="")
    return [(name, old, version) for _, _, name, old in rewrites]


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("version", help="target version, e.g. 0.1.0-preview.7")
    parser.add_argument("--dry-run", action="store_true", help="report without writing files")
    args = parser.parse_args(argv)

    logging.basicConfig(level=logging.INFO, format="%(levelname)s: %(message)s")
    root = Path(__file__).resolve().parents[1]
    try:
        changed = update(root, args.version, dry_run=args.dry_run)
    except StampError as err:
        print(f"fail: {err}", file=sys.stderr)
        return 1

    for name, old, new in changed:
        print(f"{name}: {old} -> {new}")
    if not changed:
        print(f"Nothing to do: every skill already names {args.version}.")
    elif args.dry_run:
        print(f"[DryRun] {len(changed)} skill(s)/manifest(s) would be restamped {args.version}. No files written.")
    else:
        print(f"Restamped {len(changed)} skill(s)/manifest(s) to {args.version}.")
        print(f"Next: date duack-skills/CHANGELOG.md entries for {args.version}, then commit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
