#!/usr/bin/env python3
"""Promote an Unreleased changelog section into a dated release section.

Run from the repository root by the release workflow:

    python tools/promote_changelog.py CHANGELOG.md --version 0.1.0-preview.6 --date 2026-12-03
    python tools/promote_changelog.py duack-skills/CHANGELOG.md --version 0.1.0-preview.6 --date 2026-12-03 --skills

The main changelog gets a new `## [<version>] - <date>` section; the skills
changelog keeps its per-change dates and gets only a `## <date>` heading. A
missing Unreleased section is not an error: the file is left untouched so the
two promotions can run as independent workflow steps. A missing skills
changelog is also left untouched, and re-running after a promotion is a no-op.
Promotion preserves the file's line endings: an LF changelog stays LF, and a
CRLF one stays CRLF.
"""

import argparse
import re
from datetime import date as calendar_date
from pathlib import Path

MAIN_SECTION = re.compile(
    r"^## \[Unreleased\][ \t]*\r?\n(.*?)(?=^## \[|\Z)", re.M | re.S
)
SKILLS_SECTION = re.compile(r"^## Unreleased[ \t]*\r?\n(.*?)(?=^## |\Z)", re.M | re.S)


def _newline(text):
    """The file's line ending, so inserted lines never mix LF into a CRLF file."""
    return "\r\n" if "\r\n" in text else "\n"


def _date_heading_marker(date):
    """Match an existing dated heading; `\r?` keeps a CRLF file idempotent."""
    return rf"^## {re.escape(date)}[ \t]*\r?$"


def _promote(text, section, heading_lines, marker, skip_empty=False):
    if re.search(marker, text, re.M):
        return text, False
    match = section.search(text)
    if match is None:
        return text, False
    nl = _newline(text)
    body = match.group(1).strip("\r\n")
    if skip_empty and not body:
        return text, False
    tail = text[match.end():]
    heading = nl.join(heading_lines)
    if body:
        replacement = heading + nl + nl + body + (nl + nl if tail else nl)
    else:
        replacement = heading + (nl + nl if tail else nl)
    return text[:match.start()] + replacement + tail, True


def promote_main(text, version, date):
    """Insert a dated version section and leave `[Unreleased]` empty."""
    marker = rf"^## \[{re.escape(version)}\]"
    return _promote(
        text,
        MAIN_SECTION,
        ["## [Unreleased]", "", f"## [{version}] - {date}"],
        marker,
    )


def promote_skills(text, version):
    """Fold the skills changelog's Unreleased section under the package-preview
    version heading the file's contract and plan_check demand — never a date,
    which plan_check rejects as a section key."""
    marker = rf"^## {re.escape(version)}[ \t]*\r?$"
    return _promote(
        text,
        SKILLS_SECTION,
        ["## Unreleased", "", f"## {version}"],
        marker,
        skip_empty=True,
    )


def _release_date(value):
    if not re.fullmatch(r"\d{4}-\d{2}-\d{2}", value):
        raise argparse.ArgumentTypeError("--date must be YYYY-MM-DD")
    try:
        calendar_date.fromisoformat(value)
    except ValueError:
        raise argparse.ArgumentTypeError("--date must be a real YYYY-MM-DD date")
    return value


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", help="changelog to promote")
    parser.add_argument("--version", help="release version for the main changelog")
    parser.add_argument(
        "--date", required=True, type=_release_date, help="release date (YYYY-MM-DD)"
    )
    parser.add_argument(
        "--skills",
        action="store_true",
        help="fold the skills changelog's Unreleased section under the version heading instead",
    )
    args = parser.parse_args(argv)

    if not args.version:
        parser.error("--version is required")

    path = Path(args.path)
    if args.skills and not path.exists():
        print(f"{path} not found; leaving the skills changelog untouched.")
        return 0
    # newline="" keeps the file's own line endings, so the promotion below can
    # preserve them instead of rewriting the file with the platform's choice.
    with path.open(encoding="utf-8", newline="") as handle:
        text = handle.read()
    if args.skills:
        if re.search(rf"^## {re.escape(args.version)}[ \t]*\r?$", text, re.M):
            print(f"## {args.version} already present; leaving the skills changelog untouched.")
            return 0
        promoted_text, promoted = promote_skills(text, args.version)
        missing = "No Unreleased entries to fold in the skills changelog; leaving it untouched."
        done = f"Folded skills changelog Unreleased -> {args.version}"
    else:
        if re.search(rf"^## \[{re.escape(args.version)}\]", text, re.M):
            print(f"## [{args.version}] already present; leaving the changelog untouched.")
            return 0
        promoted_text, promoted = promote_main(text, args.version, args.date)
        missing = "No ## [Unreleased] section found; leaving changelog untouched."
        done = f"Promoted Unreleased -> {args.version}"

    if promoted:
        with path.open("w", encoding="utf-8", newline="") as handle:
            handle.write(promoted_text)
        print(done)
    else:
        print(missing)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
