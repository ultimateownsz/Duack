# 02-working-contract: one contract humans and their AI assistants can
trust while the preview API changes

- Problem: a consumer or contributor pointing an AI assistant at Duack gets
  stale copied skills, duplicated rules split across AGENTS.md and
  CONTRIBUTING.md, no review lens for new public API surface, and no
  repeatable way to author decisions — so breaking changes surprise
  consumers and AI-assisted PRs fail review on conventions nobody handed
  them.
- Tracking: #78 — the initiative-level issue.
- Pinned metric: two grep-able numbers. (1) Verbatim rule statements
  duplicated between `AGENTS.md` and `CONTRIBUTING.md`: 0 (every
  review-enforceable rule has one authoritative statement, in
  `AGENTS.md`; every other surface points at it). (2) `SKILL.md` files
  under `duack-skills/` carrying a `duack:` frontmatter version field:
  15 of 15. Both recorded in the phase docs when they land.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39
- phase-04: D40 to D49, G40 to G49
- phase-05: D50 to D59, G50 to G59

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect.

- C1: one authoritative statement per rule. Any rule `qa` can enforce
  terminates in `AGENTS.md`; CONTRIBUTING.md, the style guide, and the
  agent briefs cite it, never restate it. Two copies of a rule drift
  apart; the reviewer enforces the one in `AGENTS.md` regardless.
- C2: no new process for humans. CONTRIBUTING.md stays a human-facing
  document (routes, expectations, build commands, license); its length
  target is roughly 70 lines. Anything procedural belongs to
  `AGENTS.md` or the plan workspace.
- C3: consumer-facing prose is plain English with audio-domain
  vocabulary only. Planning jargon (slice, phase, workspace shape) and
  UX-law names stay in internal files; consumers see the rule, not the
  citation.
- C4: every work item is a docs/tooling change; none touches `src/`
  behavior. Any changelog entry these phases need is a docs entry, and
  the TDD rule applies only where a script's behavior is added (the
  frontmatter/metric checks), never to prose.
- C5: the durable citation is a repo-relative markdown link; the issue
  number is the cross-artifact key (plan box, commit `Refs:` footer,
  changelog entry — grep-able in git history regardless of forge);
  forge URLs (`https://github.com/...`) are never hardcoded in planning
  or decision docs. Where a decision came from is cited as a relative
  path (`docs/plans/vnext/SHARED.md`, `REVIEWS.md`, the slice's
  `slice.md`), so the record stays agnostic to any hosting platform —
  the same reason the backend decisions live in ADRs, not issue
  threads.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason.

| Gap | Reason |
|---|---|
| No standalone security subagent | Duack has no network, auth, or secret surface; a dedicated reviewer would mostly reread `qa`'s diff. The security lens (untrusted JSON bounds, CLI path handling, the Postel trust-boundary rule) is a section in `qa`'s brief, phase-04. Revisit only on a real incident or a risky feature (network streaming, signed assets). |
| No full UX-law catalog | A 30-law style guide violates its own best laws (cognitive load; active users do not read it). Seven starter laws with mechanical review checks ship in phase-02; new laws join one at a time, on evidence, per the add-on trigger. The full mapping is kept as a backlog note in `design/` so the mapping work is not redone. |
| No per-domain agents (spatial, ducking, ...) | `duack-skills/` already carries the domain knowledge; agents would restate it. |
| No consumer-visible migration notes for pre-0.2 breaking changes | The migration summary surface (phase-03) is seeded from the Unreleased section forward; rewriting history for shipped preview.4 releases has no consumer evidence behind it. |
| No issues opened at plan time | The maintainer asked for the plan first. Checkbox issue numbers are written on each box when its work starts, per `AGENTS.md`. |
