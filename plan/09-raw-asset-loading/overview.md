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
- Scope note: four open questions ride ahead of or beside the phases,
  each as an experiment doc per `design/experiments/README.md`, each
  with prior proof the shape works. **Run order: #240 first** - its
  verdict decides where the phase-01 contract lives (each sample's own
  core versus the shared one), so the rest of the plan inherits the
  layout instead of reworking it. Then: can the core player-settings
  store carry non-audio values, small and non-breaking
  (`design/experiments/12-settings-non-audio-values.md`, #237); can a
  non-MonoGame head adopt the contract as one adapter with zero
  core changes (`design/experiments/13-third-head-adapter.md`, #238);
  can the web head fetch raw assets without widening the contract's
  sync shape (`design/experiments/14-web-async-fetch.md`, #239); and is
  a directory-per-sample layout (each sample owning its own
  engine-free core plus one project per platform head) the better
  shape for future platforms (Android, Linux, iOS) and future engines
  (`design/experiments/15-per-sample-layout.md`, #240). A
  settings phase is written only if #237 resolves yes.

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

- C1: the sandbox can install the .NET SDK but its network proxy blocks
  the NuGet feed, so package-dependent builds (the CLI's NAudio, xUnit,
  the KNI heads) verify in CI only; the pure-BCL slice (the core, the
  sample cores, the mock heads) builds and runs locally, and CI remains
  the full red/green evidence (updated 2026-12-20; 07's C1 stated no SDK
  at all).
- C2: the contract stays sample-layer. `src/Duack` remains audio-only;
  the deferred register's "Runtime codec consistency across adapters"
  is the library-side cousin of this and is not reopened by anything
  here.
- C3: no CI build step compiles the current `Duack.Sample.Web` — the
  maintainer reverted PR #231 and withdrew its re-landing PR #243 because
  the shared web head is due this initiative's layout refactor and the web
  page should showcase the crossfade sample only (register entry in
  `design/deferred.md`; tracked by #229). The explicit CI build re-lands
  with the layout phase, against the web head it produces — never before.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| (none yet) | |
