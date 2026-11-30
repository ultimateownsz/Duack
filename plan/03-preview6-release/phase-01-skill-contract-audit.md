# Phase 01: skill-contract-audit

- Problem: the 15 `duack-skills/` skills are the library's storefront —
  a consumer's AI assistant reads them instead of the changelog — and
  several behavior claims predate unreleased changes (pause freezing
  the whole state machine, `TransitionFromTrack` null on a fresh
  fade-in, the seek-verify retry loop). No pass re-checks signatures
  and claims against the code at HEAD, and a skill showing a wrong
  contract is worse than no skill: it is misleading marketing.
- Shape: a read-only agent audit over every `SKILL.md` in three lenses
  — API contract accuracy against `src/` at HEAD (the api-reviewer
  lens), behavior claims against the tests that pin them (the `qa`
  lens), and the docs-writer style contract (`docs/style-guide.md`).
  Findings are fixed as doc edits; no library behavior changes.
- Caveats: C1, C2.
- Done: every API name, signature, parameter order, and return
  contract shown in a skill matches `src/` at HEAD; every behavior
  claim is backed by a test or by code at HEAD, with the claim table
  recorded in this doc; the style contract passes over all 15 skills;
  every finding carries its `duack-skills/CHANGELOG.md` line and main
  changelog entry; `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files, `docs/plans/vnext/`, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: the `qa` verdict on the PR diff per the plan-phase PR gate
  (AGENTS.md), recorded in `docs/plans/vnext/REVIEWS.md`.

## Pinned metric

Before: unverified API claims across the 15 skills — count unknown; no
pass has ever re-checked them (the audit establishes the baseline).
Target for this phase: 0 unverified claims, with the claim table
recorded here. Record the actual count and the findings fixed when the
phase lands.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the slice or phase name; the
issue holds the problem, acceptance criteria and repro; this file holds
the status. End every implementing commit with a `Refs: #N` footer so
`git log --grep '#N'` gives the exact set to review, document or revert.
Review verdicts and audit evidence go in issue comments as evidence,
never as status.

- [ ] Walk every `SKILL.md`'s API names, signatures, parameter orders,
      and return contracts against `src/` at HEAD; record the claim
      table (skill, claim, evidence or finding) here (#92)
- [ ] Verify each skill's behavior claims against the tests that pin
      them; flag claims pinned by nothing (#92)
- [ ] Run the docs-writer style contract (`docs/style-guide.md` four
      laws, tone, no plan jargon) over all 15 skills (#92)
- [ ] Fix every finding as a doc edit, each with its
      `duack-skills/CHANGELOG.md` line and main changelog entry (#92)
- [ ] Record the final claim table and counts in this doc; tick and
      move the index row in the same commit (#92)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- (none yet)
