# 09-raw-asset-loading: one raw-asset loading pattern across the samples

- Problem: a developer copying a Duack sample to start a game inherits
  MonoGame's content pipeline setup (an `.mgcb` and its ever-changing
  builder) only because each sample loads its non-audio assets with
  ad-hoc, per-head code - the recipes exist (sprites via
  `Texture2D.FromStream` (#157), fonts via the BMFont atlas (07's D12),
  audio via the library's ogg-first resolution) but no sample teaches
  them as one mechanism, and a future non-MonoGame head (FNA,
  FlatRedBall) would rework every sample instead of one adapter (#232).
- Tracking: #232 — the initiative-level issue. Each phase checkbox names
  its own issue number, written on the box before work starts; see
  `_templates/phase.md`.
- Pinned metric: sample asset kinds loaded through the shared raw-asset
  contract, headlessly pinned: 0 of 3 before (texture, font, animation
  each load through per-head ad-hoc code), 3 of 3 after; enforced by the
  `Duack.Sample.Tests` pins the CI build runs.
- Scope note: a later phase may generalize the core player-settings store
  to carry values beyond the audio pair (desktop file, web localStorage)
  - small, non-breaking, optional and documented. That phase starts from
  an experiment doc per `design/experiments/README.md` (yes/no question,
  measurable criteria, effort time box), never from a proposal alone.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19
- (one line per phase, added when the phase doc is written)

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: the sandbox has no .NET SDK, so build/test/red-green evidence
  comes from CI; the web heads build explicitly where the solution
  build cannot carry them (07's C1, restated because the same sandbox
  builds this initiative's work).
- C2: the contract stays sample-layer. `src/Duack` remains audio-only;
  the deferred register's "Runtime codec consistency across adapters"
  is the library-side cousin of this and is not reopened by anything
  here.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| (none yet) | |
