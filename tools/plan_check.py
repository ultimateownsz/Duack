#!/usr/bin/env python3
"""Walk-test consistency check for the Duack planning workspace.

Run from the repository root:

    python tools/plan_check.py

Checks the chain of evidence the planning files describe: index rows point
at real phase docs, reserved ID ranges match the phase docs that exist,
links and internal paths in plan/ and design/ resolve, experiment docs
keep their protocol shape, and statuses use the plan vocabulary. A
ticked checkbox in a live (not Landed) phase doc carries its
'## Shipped notes' line, and no plan or design doc opens a private
changelog section: CHANGELOG.md is the only changelog, compiled from
the ledgers. The
changelog's Unreleased section keeps one ### heading per category: entries
append to the existing heading, never a second block. The skills-sync gate
fails a diff that changes public API in src/ without touching duack-skills/,
or a changed skill with no line in the skills changelog. Standard
library only. Prints "pass", or "fail:" lines and exits 1: a fail stops
the session there, per the ICM check rule.
"""

import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path.cwd()
PROBLEMS = []
SEEN = set()

DOC_PATH_ROOTS = (
    "plan/", "design/", "tools/", "AGENTS.md", "CONTRIBUTING.md",
    "CHANGELOG.md", ".opencode/",
)
STATUSES = ("Not started", "In progress", "Blocked", "Landed")
EXPERIMENT_OUTCOMES = ("Adopted", "Parked", "Rejected")
RESULT_RE = re.compile(r"Result:?\s*\**\s*(\w+)")
PUBLIC_TYPE_RE = re.compile(
    r"^[+-]\s*(public|protected)\s+"
    r"(?:(?:sealed|static|abstract|override|virtual|readonly|partial|async|new|unsafe|extern|ref)\s+)*"
    r"(?:class|record|struct|interface|enum|delegate|event)\b"
)
PUBLIC_MEMBER_RE = re.compile(
    r"^[+-]\s*(public|protected)\s+"
    r"(?:(?:sealed|static|abstract|override|virtual|readonly|partial|async|new|unsafe|extern|ref)\s+)*"
    r"[A-Za-z_][\w<>\[\],\s.?]*?\s+\w+\s*(\(|\{|=>|;)"
)
RANGE_LINE_RE = re.compile(
    r"^-\s*phase-(\d+):\s*D(\d+)\s*to\s*D(\d+),\s*G(\d+)\s*to\s*G(\d+)\s*$"
)


def fail(where, why):
    PROBLEMS.append(f"fail: {where}: {why}")


def is_separator(cell):
    return bool(cell) and set(cell) <= {"-", ":", " "}


def strip_ticks(cell):
    return cell.strip().strip("`").strip()


def check_path(path_text, where, base=ROOT):
    if (where, path_text) in SEEN:
        return
    SEEN.add((where, path_text))
    if not (base / Path(path_text)).exists():
        fail(where, f"path does not resolve: {path_text}")


def check_links_in(text, file_path):
    """Markdown links resolve relative to the file; backticked internal
    paths resolve from the repository root."""
    where = str(file_path.relative_to(ROOT))
    for m in re.finditer(r"(?<!\!)\[[^\]]*\]\(([^)]+)\)", text):
        target = m.group(1).split("#")[0].strip()
        if target and not target.startswith(("http://", "https://", "mailto:")):
            check_path(target, where, base=file_path.parent)
    for m in re.finditer(r"`([^`]+)`", text):
        token = m.group(1).strip()
        # Allow file:line references such as `tools/plan_check.py:24-27`.
        token = re.sub(r":\d[\d,\-]*$", "", token)
        if token.startswith(DOC_PATH_ROOTS) and not token.endswith("/"):
            check_path(token, where)


def row_cells(line):
    cells = [strip_ticks(c) for c in line.strip().strip("|").split("|")]
    return cells if len(cells) == 4 else []


def check_plan_index():
    index = ROOT / "plan" / "plan.md"
    where = "plan/plan.md"
    if not index.exists():
        fail(where, "missing; the planning workspace is not installed")
        return
    text = index.read_text(encoding="utf-8")
    check_links_in(text, index)
    for line in text.splitlines():
        if not line.lstrip().startswith("|"):
            continue
        cells = row_cells(line)
        if len(cells) != 4 or cells[0] in ("Initiative",) or is_separator(cells[0]) or cells[0].startswith("("):
            continue
        initiative, phase, doc, status = cells
        if not doc or not status:
            continue
        if doc != "(none yet)":
            check_path(doc, where)
        if not any(status.startswith(s) for s in STATUSES):
            fail(where, f"unknown status '{status}' (row: {initiative} {phase})")
        if status.startswith("Blocked") and "(" not in status:
            fail(where, f"a Blocked row states its blocker (row: {initiative} {phase})")


def check_initiative(folder):
    overview = folder / "overview.md"
    if not overview.exists():
        fail(str(folder), "initiative folder has no overview.md")
        return
    where = str(overview.relative_to(ROOT))
    text = overview.read_text(encoding="utf-8")
    check_links_in(text, overview)
    indexed = set()
    for line in text.splitlines():
        m = RANGE_LINE_RE.match(line)
        if m:
            indexed.add(int(m.group(1)))
    existing = set()
    for f in sorted(folder.glob("phase-*.md")):
        m = re.match(r"phase-(\d+)", f.name)
        existing.add(int(m.group(1)))
        ptext = f.read_text(encoding="utf-8")
        check_links_in(ptext, f)
        for needle in ("- Problem:", "- Shape:", "## Work"):
            if needle not in ptext:
                fail(str(f.relative_to(ROOT)), f"phase doc lost its template shape (missing {needle})")
    for num in sorted(indexed - existing):
        fail(where, f"ID ranges reserve phase-{num:02d} but no phase doc exists")
    for num in sorted(existing - indexed):
        fail(where, f"phase-{num:02d} exists but overview reserves no ID block for it")


def check_experiments():
    exp_dir = ROOT / "design" / "experiments"
    if not exp_dir.exists():
        return
    for f in sorted(exp_dir.glob("*.md")):
        if f.name == "README.md":
            continue
        where = str(f.relative_to(ROOT))
        if re.match(r"^\d+[-_]", f.name) is None:
            fail(where, "experiment doc must be named <NN>-<slug>.md")
        text = f.read_text(encoding="utf-8")
        for field in ("Question:", "Criteria:", "Time box:"):
            if field not in text:
                fail(where, f"missing field '{field}'")
        m = RESULT_RE.search(text)
        if m and m.group(1) not in EXPERIMENT_OUTCOMES:
            outcome = m.group(1)
            fail(where, f"result must be Adopted, Parked, or Rejected (saw '{outcome}')")
        check_links_in(text, f)


def check_deferred():
    deferred = ROOT / "design" / "deferred.md"
    if deferred.exists():
        check_links_in(deferred.read_text(encoding="utf-8"), deferred)


JARGON_RE = re.compile(r"\b[Ss]lice\b|\bphase-\d+\b")
FENCE_RE = re.compile(r"```.*?```|~~~.*?~~~", re.S)
SPAN_RE = re.compile(r"`[^`\n]*`")


def prose_only(text):
    """Strip fenced blocks and inline code spans: identifiers are named
    in code, jargon is banned in prose."""
    return SPAN_RE.sub("", FENCE_RE.sub("", text))


def check_todos(root=ROOT):
    """A design/TODOS.md item naming an issue whose plan checkbox is
    ticked is stale: done items are deleted, not kept."""
    todos = root / "design" / "TODOS.md"
    if not todos.exists():
        return
    ticked = set()
    for f in (root / "plan").rglob("phase-*.md"):
        for m in re.finditer(r"^\s*- \[x\].*\(#(\d+)\)", f.read_text(encoding="utf-8"), re.M):
            ticked.add(m.group(1))
    for line in todos.read_text(encoding="utf-8").splitlines():
        if not line.lstrip().startswith("-"):
            continue
        m = re.search(r"#(\d+)", line)
        if m and m.group(1) in ticked:
            fail(
                "design/TODOS.md",
                f"item names #{m.group(1)} whose plan checkbox is ticked "
                f"(a done item is deleted, not kept): {line.strip()}",
            )


def check_jargon(root=ROOT):
    """Consumer-facing prose (README, skills, changelog) carries no
    planning jargon: no slice words, no phase-number identifiers. Code
    spans and fences are exempt: identifiers are named there."""
    surfaces = [root / "README.md", root / "CHANGELOG.md"]
    skills = root / "duack-skills"
    if skills.exists():
        surfaces += sorted(p for p in skills.rglob("*.md"))
    for f in surfaces:
        if not f.exists():
            continue
        text = f.read_text(encoding="utf-8")
        stripped = prose_only(text)
        for i, line in enumerate(stripped.splitlines(), 1):
            m = JARGON_RE.search(line)
            if m:
                try:
                    where = str(f.relative_to(ROOT))
                except ValueError:
                    where = str(f)
                fail(where, f"planning jargon '{m.group(0)}' in consumer-facing prose (line {i})")


def check_no_planner_ids_in_code(root=ROOT):
    """Code comments state rules, not plan-file shorthands: a C7 or D40
    means nothing to a reader (human or agent) without the planning
    workspace open, so the plan IDs stay in the plan docs, which cite
    issues instead. Issue references (#207) remain allowed. Comment
    lines only; code tokens like Keys.D1 or a :D2 format are exempt."""
    pattern = re.compile(r"\b[CD][0-9]{1,2}\b")
    code_dirs = ["src", "tools", "samples", "tests"]
    for code_dir in code_dirs:
        base = root / code_dir
        if not base.exists():
            continue
        for f in base.rglob("*.cs"):
            if "obj" in f.parts or "bin" in f.parts:
                continue
            for i, line in enumerate(f.read_text(encoding="utf-8").splitlines(), 1):
                if "//" not in line:
                    continue
                comment = line[line.index("//"):]
                m = pattern.search(comment)
                if m and not re.search(r"(Keys\.|:D)[0-9]", comment[: m.start()] + m.group(0)):
                    where = str(f.relative_to(ROOT))
                    fail(where, f"plan-workspace id '{m.group(0)}' in a code comment "
                                f"(line {i}): state the rule or cite the issue instead")


def check_skills_changelog_structure(root=ROOT):
    """duack-skills/CHANGELOG.md groups entries by package preview: a
    copied skill folder knows the version it stamped, not the day
    something changed, so the preview is the only address it can diff
    against. Sections are '## Unreleased' (promoted into the new
    preview's section at release, like the main changelog) or
    '## <version>'; date-keyed headings fail."""
    p = root / "duack-skills" / "CHANGELOG.md"
    if not p.exists():
        return
    version = re.compile(r"^## (Unreleased|\d+\.\d+\.\d+(?:-[0-9A-Za-z.]+)?)$")
    for i, line in enumerate(p.read_text(encoding="utf-8").splitlines(), 1):
        if line.startswith("## ") and not version.match(line):
            fail("duack-skills/CHANGELOG.md",
                 f"section '{line}' (line {i}) is not a package-preview key: use "
                 f"'## Unreleased' (promoted at release) or '## <version>, never a date")


def check_readme_version_history(root=ROOT):
    """Every released version section in CHANGELOG.md has its one-liner
    in the README's '## Version history': an agent or skim-reader gets
    the arc without the full changelog, and the list cannot silently
    rot when a release forgets to add its line."""
    changelog = root / "CHANGELOG.md"
    readme = root / "README.md"
    if not changelog.exists() or not readme.exists():
        return
    released = re.findall(r"^## \[([^\]]+)\]", changelog.read_text(encoding="utf-8"), re.M)
    readme_text = readme.read_text(encoding="utf-8")
    m = re.search(r"^## Version history\s*$", readme_text, re.M)
    section = readme_text[m.end():] if m else ""
    nxt = re.search(r"^## ", section, re.M)
    if nxt:
        section = section[:nxt.start()]
    for version in released:
        if version == "Unreleased":
            continue
        if f"**{version}**" not in section:
            fail("README.md", f"released version '{version}' has no '## Version history' line")


SKILL_VALIDATOR_NAMES = ("skills-ref", "agentskills")


def check_skill_frontmatter(root=ROOT):
    """Every duack-skills/*/ directory validates against the Agent Skills
    spec when the reference validator is installed; skipped-when-absent
    keeps local doc edits tool-free, the way the BCL-only core check
    treats its empty package cache."""
    skills = root / "duack-skills"
    if not skills.exists():
        return
    exe = next((n for n in SKILL_VALIDATOR_NAMES if shutil.which(n)), None)
    if exe is None:
        return
    for d in sorted(p for p in skills.iterdir() if p.is_dir()):
        proc = subprocess.run(
            [exe, "validate", str(d)], capture_output=True, text=True
        )
        if proc.returncode != 0:
            detail = (proc.stdout + proc.stderr).strip().splitlines()
            try:
                where = str(d.relative_to(ROOT))
            except ValueError:
                where = str(d)
            fail(where,
                 f"{exe} validate rejected the skill: {detail[-1] if detail else 'exit ' + str(proc.returncode)}")


def check_changelog_headings(root=ROOT):
    """The changelog's Unreleased section keeps one heading per category:
    an entry appends to the existing ### heading instead of opening a
    second block, which is the drift duplicate '### Fixed'/'### Added'
    headings were before the consolidation. Released sections written
    before the convention keep their historical shape (AGENTS.md), and a
    promoted Unreleased copies the clean section verbatim, so the gate
    sits exactly where entries accumulate."""
    path = root / "CHANGELOG.md"
    if not path.exists():
        return
    in_unreleased = False
    in_fence = False
    seen = {}
    for i, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
        if line.lstrip().startswith("```"):
            in_fence = not in_fence
        if in_fence:
            continue
        if line.startswith("## "):
            in_unreleased = line.startswith("## [Unreleased]")
        elif in_unreleased and line.startswith("### "):
            name = line[4:].strip()
            if name in seen:
                fail("CHANGELOG.md",
                     f"second '### {name}' heading in [Unreleased] (line {i}); "
                     f"the first is at line {seen[name]} - append the entry "
                     f"to the existing heading")
            seen[name] = i


DOC_CHANGELOG_HEADING_RE = re.compile(r"^#{1,6}\s*changelog\b.*$", re.I | re.M)


def _checkbox_items(scan_text):
    """Join a wrapped checkbox into one logical item: a box may carry
    its text and its (#N) onto indented continuation lines, and a
    line-based scan would read the first line only."""
    items = []
    current = None
    for line in scan_text.splitlines():
        if line.startswith("- ["):
            if current is not None:
                items.append(current)
            current = line
        elif line[:1] in (" ", "\t") and current is not None:
            current += " " + line.strip()
        else:
            if current is not None:
                items.append(current)
            current = None
    if current is not None:
        items.append(current)
    return items


def _index_doc_statuses(root=ROOT):
    """Phase-doc path -> index status, from plan/plan.md rows."""
    statuses = {}
    index = root / "plan" / "plan.md"
    if not index.exists():
        return statuses
    for line in index.read_text(encoding="utf-8").splitlines():
        if not line.lstrip().startswith("|"):
            continue
        cells = row_cells(line)
        if len(cells) != 4 or cells[0] in ("Initiative",) or is_separator(cells[0]) or cells[0].startswith("("):
            continue
        initiative, phase, doc, status = cells
        if doc and doc != "(none yet)":
            statuses[doc] = status
    return statuses


def check_shipped_notes(root=ROOT):
    """The ledger gate: a ticked checkbox in a live (not Landed) phase
    doc must carry its one-line '## Shipped notes' entry in the same
    doc, written in the same commit as the tick (AGENTS.md, Changelog
    discipline), and it must name its issue: the ledger line is cited
    by that number, so a ticked box without one escapes the whole gate.
    Landed initiatives are frozen history; the gate sits on live work
    only. Fenced format examples are stripped first - a quoted box is
    not a ticked one. The semantic half (is an 'internal' marker
    plausible, does the compiled entry match the ledger) belongs to the
    changelog-auditor subagent."""
    statuses = _index_doc_statuses(root)
    plan = root / "plan"
    if not plan.exists():
        return
    for f in sorted(plan.rglob("phase-*.md")):
        text = f.read_text(encoding="utf-8")
        try:
            where = str(f.relative_to(root))
        except ValueError:
            where = str(f)
        status = statuses.get(where.replace(os.sep, "/"), "")
        if status.startswith("Landed"):
            continue
        scan = FENCE_RE.sub("", text)
        ticked_items = [i for i in _checkbox_items(scan) if i.startswith("- [x]")]
        ticked = []
        for item in ticked_items:
            m = re.search(r"\(#(\d+)\)", item)
            if m is None:
                fail(where,
                     f"a ticked box without its issue number: '{item}' - "
                     f"every checkbox names its issue, and its ledger line "
                     f"is cited by that number")
            else:
                ticked.append(m.group(1))
        if not ticked_items:
            continue
        m = re.search(r"^## Shipped notes\s*$", scan, re.M)
        if m is None:
            if ticked:
                fail(where,
                     f"ticked box(es) {', '.join('#' + n for n in ticked)} but "
                     f"no '## Shipped notes' section; the tick and its ledger "
                     f"line land in the same commit")
            continue
        ledger = scan[m.end():]
        nxt = re.search(r"^## ", ledger, re.M)
        if nxt:
            ledger = ledger[:nxt.start()]
        for issue in ticked:
            if f"(#{issue})" not in ledger:
                fail(where,
                     f"ticked box #{issue} has no '## Shipped notes' line "
                     f"citing it; the tick and its line land in the same "
                     f"commit")


def check_no_changelog_sections(root=ROOT):
    """Plan and design docs record outcomes in the phase's shipped-notes
    ledger, not in private changelog sections: a second changelog per
    spec is what drifts from the compiled one (AGENTS.md, Changelog
    discipline). Fenced format examples are exempt; a quoted shape is
    not a section."""
    for base in (root / "plan", root / "design"):
        if not base.exists():
            continue
        for f in sorted(base.rglob("*.md")):
            if "_templates" in f.parts:
                continue
            text = f.read_text(encoding="utf-8")
            m = DOC_CHANGELOG_HEADING_RE.search(prose_only(text))
            if m:
                try:
                    where = str(f.relative_to(root))
                except ValueError:
                    where = str(f)
                fail(where,
                     f"a '{m.group(0).strip()}' heading in a plan/design "
                     f"doc; CHANGELOG.md is the only changelog - outcomes "
                     f"go in the phase doc's '## Shipped notes'")


VERSION_TOKEN_RE = re.compile(r"\d+\.\d+\.\d+(?:-[A-Za-z0-9][A-Za-z0-9.-]*)?")


def _stamp_only_diff(patch_text):
    """A diff that only rewrites version stamps: strip every version token
    from the changed lines and the two sides must match. A restamp touches
    every SKILL.md at release prep, and the skills changelog records
    content changes, not stamp rolls - so a stamp-only change needs no
    naming line, while any content change alongside one still does."""
    removed, added = [], []
    for line in patch_text.splitlines():
        if line[:1] == "-" and line[:3] != "---":
            removed.append(VERSION_TOKEN_RE.sub("", line[1:]).strip())
        elif line[:1] == "+" and line[:3] != "+++":
            added.append(VERSION_TOKEN_RE.sub("", line[1:]).strip())
    return sorted(removed) == sorted(added)


def check_skill_sync(root=ROOT, base=None):
    """Skills-sync gate for a working diff against `base`: a changed skill
    needs its line in the skills changelog's Unreleased block, and a diff
    that changes public API in src/ needs a duack-skills change - skills
    are the per-API documentation, so API drift without a skills diff is a
    finding. The escape hatch is the docs-writer contract's own: state
    'no duack-skills change: <why>' in the CHANGELOG [Unreleased] entry.
    The base resolves from the environment (CI), then origin/master; with
    neither, the check skips - a local doc-only session without an upstream
    is not a hygiene failure, and CI owns the enforcement."""
    if base is None:
        base = os.environ.get("DUACK_SKILL_SYNC_BASE")
    if base is None:
        probe = subprocess.run(
            ["git", "rev-parse", "--verify", "--quiet", "origin/master"],
            cwd=root, capture_output=True, text=True,
        )
        if probe.returncode != 0:
            return
        base = "origin/master"
    diff = subprocess.run(
        ["git", "diff", "--name-only", f"{base}...HEAD"],
        cwd=root, capture_output=True, text=True,
    )
    if diff.returncode != 0:
        return
    files = [line.strip() for line in diff.stdout.splitlines() if line.strip()]

    skills_changelog = root / "duack-skills" / "CHANGELOG.md"
    unreleased = ""
    if skills_changelog.exists():
        match = re.search(
            r"^## Unreleased[ \t]*\r?\n(.*?)(?=^## |\Z)",
            skills_changelog.read_text(encoding="utf-8"), re.M | re.S,
        )
        if match:
            unreleased = match.group(1)
    changed_skills = []
    for f in files:
        skill = re.match(r"duack-skills/([^/]+)/SKILL\.md$", f)
        if skill:
            changed_skills.append(skill.group(1))
        elif f == "duack-skills/MIGRATION.md":
            changed_skills.append("migration")
    for name in changed_skills:
        if name in unreleased:
            continue
        patch = subprocess.run(
            ["git", "diff", f"{base}...HEAD", "--",
             f"duack-skills/{name}/SKILL.md"],
            cwd=root, capture_output=True, text=True,
        )
        if _stamp_only_diff(patch.stdout):
            continue
        fail("duack-skills/CHANGELOG.md",
             f"skill '{name}' changed against {base} but the Unreleased "
             f"block has no line naming it")

    skills_changed = bool(changed_skills) or any(
        f.startswith("duack-skills/") for f in files
    )
    public_surface = False
    for f in files:
        if not f.startswith("src/"):
            continue
        patch = subprocess.run(
            ["git", "diff", f"{base}...HEAD", "--", f],
            cwd=root, capture_output=True, text=True,
        )
        for line in patch.stdout.splitlines():
            if line[:1] in ("+", "-") and line[:3] not in ("+++", "---"):
                if PUBLIC_TYPE_RE.search(line) or PUBLIC_MEMBER_RE.search(line):
                    public_surface = True
                    break
        if public_surface:
            break
    if public_surface and not skills_changed:
        marker = "no duack-skills change"
        stated = False
        main_changelog = root / "CHANGELOG.md"
        if main_changelog.exists():
            match = re.search(
                r"^## \[Unreleased\][ \t]*\r?\n(.*?)(?=^## |\Z)",
                main_changelog.read_text(encoding="utf-8"), re.M | re.S,
            )
            stated = bool(match) and marker in match.group(1).lower()
        if not stated:
            fail("duack-skills/",
                 f"the diff changes public API in src/ against {base} but "
                 f"touches no duack-skills file; update the matching skills, "
                 f"or state '{marker}: <why>' in the CHANGELOG [Unreleased] "
                 f"entry")


def scan_workspace_docs():
    """Link-check every planning doc, including subsystem write-ups an
    agent adds later under design/."""
    for base in (ROOT / "plan", ROOT / "design"):
        if not base.exists():
            continue
        for f in sorted(base.rglob("*.md")):
            if "_templates" in f.parts:
                continue
            check_links_in(f.read_text(encoding="utf-8"), f)


def main():
    if not (ROOT / "plan").exists():
        print("fail: plan/ is missing; the planning workspace is not installed")
        sys.exit(1)
    check_plan_index()
    for folder in sorted(p for p in (ROOT / "plan").iterdir() if p.is_dir() and p.name != "_templates"):
        check_initiative(folder)
    check_experiments()
    check_todos(ROOT)
    check_jargon(ROOT)
    check_changelog_headings(ROOT)
    check_shipped_notes(ROOT)
    check_no_changelog_sections(ROOT)
    check_skill_sync(ROOT)
    check_skill_frontmatter(ROOT)
    check_no_planner_ids_in_code(ROOT)
    check_skills_changelog_structure(ROOT)
    check_readme_version_history(ROOT)
    scan_workspace_docs()
    if PROBLEMS:
        print("\n".join(PROBLEMS))
        print(f"fail: {len(PROBLEMS)} problem(s). Fix the files, not the explanation.")
        sys.exit(1)
    print("pass")


if __name__ == "__main__":
    main()
