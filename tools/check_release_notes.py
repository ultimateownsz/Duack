#!/usr/bin/env python3
"""Refuse release notes that would publish the whole project history.

The release workflow renders release-notes.md with git-cliff, then runs this
check before the NuGet push and the changelog promotions. git-cliff emits a
`[Compare prev...tag]` line only when a previous tag resolved; a clone that
lost its tags renders every commit under the one current heading with no
compare link. That case must fail loudly, not publish silently.

    python tools/check_release_notes.py release-notes.md --tag v0.1.0-preview.6
    python tools/check_release_notes.py release-notes.md --tag v0.1.0-preview.6 \\
        --previous v0.1.0-preview.5

`--first-release` exists for the project's genuine first release, which has no
previous tag to compare against; the workflow never passes it, so a real first
release runs this check by hand with that flag.
"""

import argparse
import re
import sys
from pathlib import Path

HEADING = re.compile(r"^## \[", re.M)


def check_notes(text, tag, previous=None, first_release=False):
    """Return the reasons these notes must not be published (empty list is OK)."""
    problems = []
    headings = HEADING.findall(text)
    if len(headings) != 1:
        problems.append(f"expected exactly one release heading, found {len(headings)}")
    expected_heading = f"## [{tag.removeprefix('v')}]"
    if not re.search(rf"^{re.escape(expected_heading)}", text, re.M):
        problems.append(f"the notes heading does not name {tag}")
    if previous:
        compare = f"compare/{previous}...{tag}"
        if compare not in text:
            problems.append(f"missing compare link for {previous}...{tag}")
    elif not first_release:
        problems.append(
            "the previous tag did not resolve; refusing to render the whole history "
            "(pass --first-release only for the project's first release)"
        )
    return problems


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", help="rendered release notes to check")
    parser.add_argument("--tag", required=True, help="tag being released")
    parser.add_argument("--previous", help="previous v* tag used for the delta")
    parser.add_argument(
        "--first-release",
        action="store_true",
        help="allow notes without a compare link (project's first release only)",
    )
    args = parser.parse_args(argv)

    text = Path(args.path).read_text(encoding="utf-8")
    problems = check_notes(text, args.tag, args.previous, args.first_release)
    if problems:
        print("ERROR: refusing to publish these release notes:", file=sys.stderr)
        for problem in problems:
            print(f"  - {problem}", file=sys.stderr)
        return 1
    print(f"release notes OK for {args.tag} (one heading)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
