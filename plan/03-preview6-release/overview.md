# 03-preview6-release: ship preview.6 with verified skill contracts, shipped IntelliSense docs, and marketplace-ready skills

- Problem: a consumer installing the December preview packages gets no
  IntelliSense at all (no `GenerateDocumentationFile`, so no XML ships
  with the NuGet packages), the skills — the library's storefront —
  don't say what to install per feature or where each feature works,
  and no pass re-checks the skills' API claims against the code before
  that storefront gets marketed. Shipping preview.6 now would publish
  unenforced contracts and unverified marketing.
- Tracking: none — each phase's issue carries its work; the phase docs
  name their issue on every box.
- Pinned metric: undocumented public members in packed output — 0.
  Enforced by a CI check (added in phase-03) that packs the shipped
  projects and asserts each emits a non-empty `.xml` (three library
  projects at first; the CLI tool package joined the set in the same
  phase, D31); the
  skill-side half (zero unverified API claims) is enforced by the
  claim table phase-01 records and `tools/plan_check.py`'s existing
  jargon gate.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

Planned order: phase-01 the skill contract audit, then the
marketplace-skills phase (per-skill install sections, availability
lines, frontmatter package lists), then the docs-ship phase
(`GenerateDocumentationFile`), then release prep, then the release-notes
pipeline (tagged-delta GitHub Release notes and split changelog
promotions). Each phase's ID line is added when its doc is written, just
before it starts.

Recorded for release prep (phase-04), so it is not lost as a
post-release afterthought: after the stamp refresh and once the
preview.6 tag is live, the maintainer creates the skills.sh pack from
the freshly stamped `duack-skills/` tree in the skills.sh web UI
(Vercel sign-in; packs pin a tree hash, so build it once after the
refresh, never before), records the pack link in
`duack-skills/README.md` next to the `npx skills add` one-liner, and
that box lands in the phase-04 doc when it is written. Marketplace
marketing waits for it; installing by repo URL works from the #101
merge regardless.

Also recorded for phase-04: wire the Agent Skills spec's reference
validator (`skills-ref validate`, the check that caught the adapters
skill's unquoted `core:` description — G40) into the mechanical
checks, so no future frontmatter edit breaks strict YAML parsers
silently. Shape: `tools/plan_check.py` runs the validator over every
duack-skills/*/ directory when it is on PATH (a skipped-when-absent
soft gate keeps local doc edits tool-free, the way the BCL-only core
check treats its empty package cache), or a small CI step runs it
against all 15 skills; the phase-04 doc picks the shape and its box
lands when the doc is written.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39
- phase-04: D40 to D49, G40 to G49
- phase-05: D50 to D59, G50 to G59

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: docs-only phases carry no library-test obligation (the
  02-working-contract phase-01 precedent), but every change still lands
  its `CHANGELOG.md` entry in a dated subsection — no slice or phase
  names in the entry.
- C2: skill-content changes ride both `duack-skills/CHANGELOG.md` and
  the main `CHANGELOG.md` (the coupling rule). The skills'
  `metadata.duack` stamps stay at the last shipped package
  (0.1.0-preview.5) until phase-04's release-prep refresh.
- C3: build, pack, and trim verification need the .NET SDK; where the
  environment lacks it, the commands and their output are recorded in
  the phase's issue as evidence from a machine that has it — never
  assumed.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| (none yet) | |
