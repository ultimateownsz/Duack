#!/usr/bin/env python3
"""Promote an Unreleased changelog section into a dated release section.

Run from the repository root by the release workflow:

    python tools/promote_changelog.py CHANGELOG.md --version 0.1.0-preview.6 --date 2026-12-03
    python tools/promote_changelog.py duack-skills/CHANGELOG.md --date 2026-12-03 --skills

The main changelog gets a new `## [<version>] - <date>` section; the skills
changelog keeps its per-change dates and gets only a `## <date>` heading. A
missing Unreleased section is not an error: the file is left untouched so the
two promotions can run as independent workflow steps. A missing skills
changelog is also left untouched, and re-running after a promotion is a no-op.
"""

import argparse
import re
from pathlib import Path

MAIN_SECTION = re.compile(
    r"^## \[Unreleased\][ \t]*\r?\n(.*?)(?=^## \[|\Z)", re.M | re.S
)
SKILLS_SECTION = re.compile(r"^## Unreleased[ \t]*\r?\n(.*?)(?=^## |\Z)", re.M | re.S)


def _promote(text, section, heading, marker, skip_empty=False):
    if re.search(marker, text, re.M):
        return text, False
    match = section.search(text)
    if match is None:
        return text, False
    body = match.group(1).strip("\n")
    if skip_empty and not body:
        return text, False
    tail = text[match.end():]
    if body:
        replacement = heading + "\n\n" + body + ("\n\n" if tail else "\n")
    else:
        replacement = heading + ("\n\n" if tail else "\n")
    return text[:match.start()] + replacement + tail, True


def promote_main(text, version, date):
    """Insert a dated version section and leave `[Unreleased]` empty."""
    marker = rf"^## \[{re.escape(version)}\]"
    return _promote(
        text, MAIN_SECTION, f"## [Unreleased]\n\n## [{version}] - {date}", marker
    )


def promote_skills(text, date):
    """Date the skills changelog's Unreleased section (no version heading)."""
    marker = rf"^## {re.escape(date)}[ \t]*$"
    return _promote(
        text,
        SKILLS_SECTION,
        f"## Unreleased\n\n## {date}",
        marker,
        skip_empty=True,
    )


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", help="changelog to promote")
    parser.add_argument("--version", help="release version for the main changelog")
    parser.add_argument("--date", required=True, help="release date (YYYY-MM-DD)")
    parser.add_argument(
        "--skills",
        action="store_true",
        help="date the skills changelog's Unreleased section instead",
    )
    args = parser.parse_args(argv)

    if not args.skills and not args.version:
        parser.error("--version is required unless --skills is given")
    if args.skills and args.version:
        parser.error("--version is not valid with --skills")

    path = Path(args.path)
    if args.skills and not path.exists():
        print(f"{path} not found; leaving the skills changelog untouched.")
        return 0
    text = path.read_text(encoding="utf-8")
    if args.skills:
        if re.search(rf"^## {re.escape(args.date)}[ \t]*$", text, re.M):
            print(f"## {args.date} already present; leaving the skills changelog untouched.")
            return 0
        promoted_text, promoted = promote_skills(text, args.date)
        missing = "No Unreleased entries to date in the skills changelog; leaving it untouched."
        done = f"Dated skills changelog Unreleased -> {args.date}"
    else:
        if re.search(rf"^## \[{re.escape(args.version)}\]", text, re.M):
            print(f"## [{args.version}] already present; leaving the changelog untouched.")
            return 0
        promoted_text, promoted = promote_main(text, args.version, args.date)
        missing = "No ## [Unreleased] section found; leaving changelog untouched."
        done = f"Promoted Unreleased -> {args.version}"

    if promoted:
        path.write_text(promoted_text, encoding="utf-8")
        print(done)
    else:
        print(missing)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
