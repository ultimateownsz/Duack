Phase 01: contributing-split

- Problem: `CONTRIBUTING.md` carries both the human experience (routes,
  expectations, license) and the agent machinery (TDD procedure verbatim,
  commit footer mechanics, issue-title form), and `AGENTS.md` restates
  the same rules — so the two sources drift and a human's AI assistant
  never sees the working contract.
- Shape: CONTRIBUTING.md keeps the human voice (three routes, what
  happens next, PR checklist, AI-assisted work, scope boundaries, build
  and test, license) at roughly 70 lines; the procedural detail moves
  to `AGENTS.md` (which already holds most of it, so the move is mostly
  deletion); one commit-reference direction survives; the AI-assisted
  work section gains a pointer at the reviewer briefs.
- Caveats: C1, C2, C3, C4, C5.
- Done: no review-enforceable rule is stated twice; `python
  tools/plan_check.py` passes; the pinned metric (1) reads 0 with the
  grep pair recorded in this doc.

## Pinned metric

Before: 4+ verbatim duplicate rule statements (TDD procedure,
Conventional Commits/Refs footers, BCL purity, deferred-register flow)
between `AGENTS.md` and `CONTRIBUTING.md`. Target for this phase: 0
duplicated review-enforceable statements; every moved rule points one
way at `AGENTS.md`. Record the grep pair (search string, both files)
here when the phase lands.

Landed 2026-11-28 (#79): 0. Grep pair: `grep -rn "write a failing
test that pins the expected behavior" CONTRIBUTING.md README.md docs/
duack-skills/ .opencode/` → 0 hits (the procedure lives once, in
`AGENTS.md`); `grep -c "Never add a package or project reference"
CONTRIBUTING.md` → 0 (the architectural rule lives once, in
`AGENTS.md`); `grep -c "lists exactly the commits" CONTRIBUTING.md` →
0 (the `Refs:` rationale lives once, in `AGENTS.md`). CONTRIBUTING.md
still describes the deferred-register flow in "What happens next" —
description of the contributor experience, not the rule statement;
the rule lives in `AGENTS.md`'s rules of engagement.

## Work

The checkbox list is the phase's truth. Each box carries its issue
number, created before the work starts: `- [ ] <step> (#N)`.

- [x] Restructure CONTRIBUTING.md: keep routes/what-happens-next/PR
  checklist/AI-assisted work/scope/build-and-test/license; replace the
  TDD and Commits sections with short expectation statements plus
  pointers to `AGENTS.md`; trim the scope-boundary BCL restatement to
  one pointer. (#79)
- [x] Move the procedural detail into `AGENTS.md` where it is not
  already there: the issue-title Conventional Commits form and the
  `Refs:` footer rationale are already covered — verify, do not
  restate; the "context, not Scene" API-term rule moves next to the
  architectural rules; package naming facts land where phase-01
  decides (D10 range). (#79)
- [x] Fix the circular commit reference: `AGENTS.md` currently says
  commits follow CONTRIBUTING.md while restating the rule itself
  (`AGENTS.md` lines 135 and 145-151); one direction survives, the
  other points. (#79)
- [x] Add the AI-assistance pointer section to CONTRIBUTING.md: point
  contributors' tools at `AGENTS.md` and `.opencode/agents/` (call
  them "working briefs" or "reviewer briefs", not "agents", so
  tool-agnostic contributors read it); keep the "you own all of it"
  accountability line intact. (#79)
- [x] State the C5 citation rule once in `AGENTS.md`'s plan-conventions
  section: issue number as the cross-artifact key, repo-relative link
  as the durable citation, no hardcoded forge URLs in planning or
  decision docs. (#79)
- [x] Trim the stale code-first detail in `AGENTS.md` (the
  `audio-config.json`/`legacy/pre-refactor` compatibility sentences; the
  code-first rule and the active-JSON list stay) and add the post-merge
cleanup rule: what the merge consumed is disposed of like the branch
(`design/TODOS.md` lines closed by the work, scratch files); the
record files stay (phase docs, slice files, `REVIEWS.md`) because
`plan_check.py` resolves their paths and the citations rule points at
them. The cleanup rule itself: the git worktree a phase was worked in
is removed after merge (`git worktree remove`), the way the branch is
deleted. Also spot-checked docs against the current API: `MasterMuted`,
`DuckRatioFor`, and the `With*MasterVolume` builders referenced in the
README and skills all still exist (slice F kept them compiling), and
the removed members (`AudioConfig.MasterVolume`, `SfxConfig.Buses`)
appear nowhere. (#79)
- [x] Record the pinned-metric grep pair in this doc and tick the
  boxes in the same commit as the work. (#79)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order.

- D10 — Naming facts split by audience. Package IDs and namespaces
  are consumer-facing facts and live in the README; the "context, not
  Scene" API-term rule is reviewer-enforceable and moved into
  `AGENTS.md`'s architectural rules. CONTRIBUTING.md carries no rule a
  reviewer enforces (2026-11-28, #79).
