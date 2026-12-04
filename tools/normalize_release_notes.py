#!/usr/bin/env python3
"""De-duplicate the release body git-cliff renders and fix scope heading casing.

The release workflow renders release-notes.md with git-cliff, normalises it
here, then runs tools/check_release_notes.py before anything is published.

Two defects are fixed:

- A PR merged with a merge commit whose subject is itself conventional renders
  twice: once as the branch commit, once as the merge commit carrying the
  `(#123)` reference. Within one section the reference-less twin is dropped, so
  the surviving bullet keeps the reference. Exact repeats collapse, while two
  bullets that merely share a sentence but carry different references are kept.
- git-cliff upper-cases only the first character of a scope, so the release
  body reads `### Ci` and `### Mono game`. Known scopes are spelled the way the
  repo spells them; everything else is untouched.

    python tools/normalize_release_notes.py release-notes.md

The file is edited in place, keeps its own line endings, and re-running is a
no-op.
"""

import argparse
import re
from pathlib import Path

SCOPE_HEADING = re.compile(r"^### (\S.*?)[ \t]*$")
CANONICAL_SCOPES = {
    "ci": "CI",
    "net8": ".NET 8",
    "webaudio": "WebAudio",
    "mono game": "MonoGame",
}
REF_SUFFIX = re.compile(r"\s*\(#\d+(?:,\s*#\d+)*\)$")


def _newline(text):
    """The file's line ending, so a rewrite never flips a CRLF file to LF."""
    return "\r\n" if "\r\n" in text else "\n"


def _without_reference(bullet):
    return REF_SUFFIX.sub("", bullet).strip()


def _dedupe_run(run, keep):
    """Mark the bullet lines of one contiguous run that should survive."""
    referenced = {
        _without_reference(bullet) for bullet in run.values() if REF_SUFFIX.search(bullet)
    }
    seen = set()
    for index, bullet in run.items():
        has_reference = bool(REF_SUFFIX.search(bullet))
        if not has_reference and _without_reference(bullet) in referenced:
            continue
        signature = (bullet if has_reference else _without_reference(bullet), has_reference)
        if signature in seen:
            continue
        seen.add(signature)
        keep.add(index)


def normalize(text):
    """Return the normalised text and counts of what changed."""
    nl = _newline(text)
    lines = text.split(nl)
    keep = set()
    headings_renamed = 0

    for index, line in enumerate(lines):
        match = SCOPE_HEADING.match(line)
        if match:
            canonical = CANONICAL_SCOPES.get(match.group(1).lower())
            if canonical and canonical != match.group(1):
                lines[index] = f"### {canonical}"
                headings_renamed += 1

    run = {}
    for index, line in enumerate(lines):
        if line.startswith("- "):
            run[index] = line[2:]
            continue
        if run:
            _dedupe_run(run, keep)
            run = {}
    if run:
        _dedupe_run(run, keep)

    duplicates_removed = 0
    kept = []
    for index, line in enumerate(lines):
        if line.startswith("- ") and index not in keep:
            duplicates_removed += 1
            continue
        kept.append(line)

    return nl.join(kept), {
        "duplicates_removed": duplicates_removed,
        "headings_renamed": headings_renamed,
    }


def _plural(count, noun):
    return f"{count} {noun}" + ("" if count == 1 else "s")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", help="rendered release notes to normalise in place")
    args = parser.parse_args(argv)

    path = Path(args.path)
    with path.open(encoding="utf-8", newline="") as handle:
        text = handle.read()
    normalised, stats = normalize(text)

    if normalised == text:
        print("Release notes are already normal.")
        return 0

    with path.open("w", encoding="utf-8", newline="") as handle:
        handle.write(normalised)

    changes = []
    if stats["duplicates_removed"]:
        changes.append(f"removed {_plural(stats['duplicates_removed'], 'duplicate bullet')}")
    if stats["headings_renamed"]:
        changes.append(f"renamed {_plural(stats['headings_renamed'], 'scope heading')}")
    print("; ".join(changes).capitalize() + ".")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
