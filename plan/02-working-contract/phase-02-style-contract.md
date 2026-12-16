Phase 02: style-contract

- Problem: the "preview breaking" convention lives in
  `docs/plans/vnext/SHARED.md` (§9), which `qa` does not treat as its
  constraint source, so a breaking change can land without the
  changelog prefix `qa` could have enforced; and no written contract
  exists for how the API, skills, and docs speak to consumers.
- Shape: `AGENTS.md` gains the preview-breaking rule (breaking changes
  need an additive-first justification, a CHANGELOG "preview breaking"
  entry with a "What breaks for consumers" paragraph, and matching
  skills updates); `.opencode/style-guide.md` carries seven starter UX laws
  (Paradox of the Active User, Cognitive Load/Chunking, Jakob's Law,
  Miller's Law, Peak-End Rule, Von Restorff Effect, Postel's Law), each
  as law → one-line Duack rule → citation to https://lawsofux.com, plus
  the add-on trigger (a new law joins only when a real incident maps to
  it, recorded as an ADR naming the incident); the full 30-law mapping
  lands as a backlog note in `design/`; the `docs-writer` brief cites
  the guide.
- Caveats: C1, C3, C4.
- Done: `AGENTS.md` states the preview-breaking rule; the style guide
  exists with the seven laws and the add-on trigger; the docs-writer
  brief cites `.opencode/style-guide.md` as its style contract; the backlog
  note exists in `design/`; `plan_check.py` passes.

## Pinned metric

Before: no style contract; the preview-breaking rule stated once, in a
plan file `qa` does not read. Target for this phase: the rule stated
once in `AGENTS.md`; the guide holds exactly seven law entries with
citations; the add-on trigger stated once in the guide. Record the
seven-entry count and the `AGENTS.md` line here when the phase lands.

Landed 2026-11-29 (#81): the preview-breaking rule is stated once, in
`AGENTS.md` (the "Preview API discipline: additive changes first"
architectural bullet); the guide holds exactly seven law entries
(`grep -c "Citation:" .opencode/style-guide.md` \u2192 7), the add-on trigger
stated once (`grep -c "Add-on trigger" .opencode/style-guide.md` \u2192 1);
the SHARED.md \u00a79 line now points at `AGENTS.md` (C1).

## Work

The checkbox list is the phase's truth. Each box carries its issue
number, created before the work starts: `- [ ] <step> (#N)`.

- [x] Promote the preview-breaking rule into `AGENTS.md`: additive
  changes first; a breaking change requires a CHANGELOG "preview
  breaking" entry with a "What breaks for consumers" paragraph and
  matching skills updates; each breaking surface gets its own entry so
  it stays an independent revert unit. Keep the SHARED.md §9 statement
  as a pointer, per C1. (#81)
- [ ] Write `.opencode/style-guide.md`: the seven starter laws grouped by
  use case (API surface, skills and docs, error messages, runtime),
  each entry law → one-line Duack rule → lawsofux.com citation; a top
  note that `AGENTS.md` already implements several laws (Zeigarnik,
  Occam, Parkinson, Cognitive Bias equivalents) and the guide covers
  only what no rule owns; the add-on trigger rule. The guide's
  consumer-facing wording rules (C3) are enforced mechanically by the
  phase-05 jargon check once it lands — the guide states the rule, the
  script holds the line. (#81)
- [ ] Write the UX-law mapping backlog note in `design/` (full
  lawsofux.com catalog mapped to Duack use cases, marked as backlog:
  entries join the guide only per the add-on trigger). (#81)
- [ ] Point the `docs-writer` brief at `.opencode/style-guide.md` as its
  style contract, without restating the laws (C1). (#81)
- [ ] Record the pinned-metric counts in this doc and tick the boxes
  in the same commit as the work. (#81)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order.

- D20: the style guide groups its seven laws by use case (API surface,
  skills and docs, error messages, runtime) rather than by law name,
  so a writer or reviewer enters at the surface being touched; every
  law sits next to the rule it produces. (#81)
- G20: lawsofux.com has no standalone "cognitive load" law page;
  chunking lives under Miller's Law. The guide's "Cognitive load /
  chunking" and "Miller's Law" entries cite the same page with different
  Duack rules (each skill owns one topic; keep wirings to about seven
  named steps). The duplication is a known fact, not drift.
