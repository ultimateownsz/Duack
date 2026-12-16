#!/usr/bin/env python3
"""Walk-test consistency check for the Duack planning workspace.

Run from the repository root:

    python tools/plan_check.py

Checks the chain of evidence the planning files describe: index rows point
at real phase docs, reserved ID ranges match the phase docs that exist,
links and internal paths in plan/ and design/ resolve, experiment docs
keep their protocol shape, and statuses use the plan vocabulary. The
changelog's Unreleased section keeps one ### heading per category: entries
append to the existing heading, never a second block. Standard
library only. Prints "pass", or "fail:" lines and exits 1: a fail stops
the session there, per the ICM check rule.
"""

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
    check_skill_frontmatter(ROOT)
    scan_workspace_docs()
    if PROBLEMS:
        print("\n".join(PROBLEMS))
        print(f"fail: {len(PROBLEMS)} problem(s). Fix the files, not the explanation.")
        sys.exit(1)
    print("pass")


if __name__ == "__main__":
    main()
