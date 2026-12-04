#!/usr/bin/env python3
"""Group the release body git-cliff renders into stable sections, then de-duplicate it.

The release workflow renders release-notes.md with git-cliff, normalises it
here, then runs tools/check_release_notes.py before anything is published.

Three defects are fixed:

- git-cliff groups by conventional-commit scope, so the body has one heading
  per scope (`### Music`, `### Buses`, `### Ci`, ...) - roughly two dozen on a
  busy release, with related scopes split apart. Scopes are folded into the
  fixed section order below, so a reader sees Features, Adapters, Samples,
  Docs, CI/CD and General: never the commit's scope taxonomy.
- A PR merged with a merge commit whose subject is itself conventional renders
  twice: once as the branch commit, once as the merge commit carrying the
  `(#123)` reference. Within one section and change type the reference-less
  twin is dropped, so the surviving bullet keeps the reference. Exact repeats
  collapse, while two bullets that merely share a sentence but carry different
  references are kept.
- git-cliff upper-cases only the first character of a scope, so the release
  body reads `### Ci` and `### Mono game`. Scopes are matched case-insensitively
  and spelled the way the repo spells them.

    python tools/normalize_release_notes.py release-notes.md

The file is edited in place, keeps its own line endings, and re-running is a
no-op.
"""

import argparse
import re
from pathlib import Path

SECTION_ORDER = ("Features", "Adapters", "Samples", "Docs", "CI/CD", "General")

SCOPE_SECTIONS = {
    # Core library features.
    "music": "Features",
    "playlists": "Features",
    "buses": "Features",
    "sfx": "Features",
    "crossfade": "Features",
    "mix states": "Features",
    "player settings": "Features",
    "voice limiter": "Features",
    "spatial": "Features",
    "config": "Features",
    "clock": "Features",
    "track duration": "Features",
    "core": "Features",
    "audio playback": "Features",
    "audioplayback": "Features",
    "mediaplayer": "Features",
    "ducking": "Features",
    "effects": "Features",
    # Backend glue and browser/interop packages.
    "monogame": "Adapters",
    "mono game": "Adapters",
    "kni": "Adapters",
    "flatredball": "Adapters",
    "net8": "Adapters",
    "net 8": "Adapters",
    ".net 8": "Adapters",
    "web": "Adapters",
    "webaudio": "Adapters",
    # Runnable examples.
    "sample": "Samples",
    "samples": "Samples",
    # Prose, skills and the planning workspace.
    "docs": "Docs",
    "skills": "Docs",
    "changelog": "Docs",
    "readme": "Docs",
    "contributing": "Docs",
    "audit log": "Docs",
    "audit": "Docs",
    "design": "Docs",
    "plan": "Docs",
    "plans": "Docs",
    "agents": "Docs",
    "pr review": "Docs",
    # Build, release and repository automation.
    "ci": "CI/CD",
    "cd": "CI/CD",
    "release": "CI/CD",
    "build": "CI/CD",
    "pages": "CI/CD",
}

SECTION_BY_KEY = {section.lower(): section for section in SECTION_ORDER}

TYPE_ORDER = (
    "Added",
    "Changed",
    "Deprecated",
    "Removed",
    "Fixed",
    "Security",
    "Internal",
)
TYPE_NAMES = {name.lower(): name for name in TYPE_ORDER}

SCOPE_HEADING = re.compile(r"^### (\S.*?)[ \t]*$")
TYPE_HEADING = re.compile(r"^#### (\S.*?)[ \t]*$")
REF_SUFFIX = re.compile(r"\s*\(#\d+(?:,\s*#\d+)*\)$")


def _newline(text):
    """The file's line ending, so a rewrite never flips a CRLF file to LF."""
    return "\r\n" if "\r\n" in text else "\n"


def _scope_key(scope):
    """Case-fold a scope and treat dashes/underscores as word separators."""
    return re.sub(r"[-_\s]+", " ", scope.strip().lower())


def _section_for(scope):
    key = _scope_key(scope)
    if key in SECTION_BY_KEY:
        return SECTION_BY_KEY[key]
    return SCOPE_SECTIONS.get(key, "General")


def _type_name(heading):
    return TYPE_NAMES.get(heading.strip().lower(), heading.strip())


def _type_rank(name, first_seen):
    if name in TYPE_ORDER:
        return (TYPE_ORDER.index(name), name)
    return (len(TYPE_ORDER), first_seen[name], name)


def _without_reference(bullet):
    return REF_SUFFIX.sub("", bullet).strip()


def _dedupe_run(run, keep):
    """Mark the bullet lines of one run that should survive."""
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


def _dedupe_body(body):
    """Drop duplicate bullets from one merged section/type block."""
    run = {index: line[2:] for index, line in enumerate(body) if line.startswith("- ")}
    keep = set()
    _dedupe_run(run, keep)

    kept = []
    removed = 0
    for index, line in enumerate(body):
        if index in run and index not in keep:
            removed += 1
            continue
        kept.append(line)
    return kept, removed


def _trim_blank_edges(lines):
    start = 0
    end = len(lines)
    while start < end and lines[start].strip() == "":
        start += 1
    while end > start and lines[end - 1].strip() == "":
        end -= 1
    return lines[start:end]


def normalize(text):
    """Return the normalised text and counts of what changed."""
    nl = _newline(text)
    lines = text.split(nl)

    preamble = []
    groups = []  # [scope heading, change type, body lines]
    scope_headings = []
    scope = None
    group = None
    seen_scope = False

    for line in lines:
        scope_match = SCOPE_HEADING.match(line)
        if scope_match:
            seen_scope = True
            scope = scope_match.group(1)
            scope_headings.append(scope)
            group = None
            continue
        type_match = TYPE_HEADING.match(line)
        if seen_scope and type_match:
            group = [scope, _type_name(type_match.group(1)), []]
            groups.append(group)
            continue
        if not seen_scope:
            preamble.append(line)
            continue
        if group is not None:
            group[2].append(line)

    blocks = {}  # (section, type) -> body lines
    first_seen = {}
    for scope, change_type, body in groups:
        section = _section_for(scope)
        key = (section, change_type)
        blocks.setdefault(key, []).extend(_trim_blank_edges(body))
        first_seen.setdefault(change_type, len(first_seen))

    duplicates_removed = 0
    sections = 0
    chunks = []
    for section in SECTION_ORDER:
        present = [
            change_type
            for (candidate, change_type) in blocks
            if candidate == section
        ]
        if not present:
            continue
        present.sort(key=lambda name: _type_rank(name, first_seen))
        block = [f"### {section}"]
        for change_type in present:
            body, removed = _dedupe_body(blocks[(section, change_type)])
            duplicates_removed += removed
            body = _trim_blank_edges(body)
            if not body:
                continue
            block.extend(["", f"#### {change_type}", ""])
            block.extend(body)
        if len(block) == 1:
            continue
        sections += 1
        chunks.append(block)

    merged = sum(1 for heading in scope_headings if _section_for(heading) != heading)

    parts = _trim_blank_edges(preamble)
    for chunk in chunks:
        if parts:
            parts.append("")
        parts.extend(chunk)

    result = nl.join(parts)
    if text.endswith(nl) and not result.endswith(nl):
        result += nl

    return result, {
        "duplicates_removed": duplicates_removed,
        "scope_headings": len(scope_headings),
        "sections": sections,
        "sections_merged": merged,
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
    if stats["sections_merged"]:
        changes.append(
            f"mapped {_plural(stats['scope_headings'], 'scope heading')} "
            f"into {_plural(stats['sections'], 'section')}"
        )
    if stats["duplicates_removed"]:
        changes.append(f"removed {_plural(stats['duplicates_removed'], 'duplicate bullet')}")
    if not changes:
        changes.append("rewrote the release notes")
    message = "; ".join(changes)
    print(message[0].upper() + message[1:] + ".")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
