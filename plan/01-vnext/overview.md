# 01-vnext: the Duack vNext feature set

- Problem: an indie C# game dev (the target user) hand-rolled buses,
  FX racks, voice caps, and 2D positional sound in his own game because
  Duack lacked them; every game that needs the same four things hits the
  same wall in the public preview packages.
- Tracking: none - the initiative predates the issue-per-box rule; the
  boxes in the phase docs name the issues that actually tracked the
  work (#31, #34, #36, #38, #40, #41, #44, #46, #68, #127).
- Pinned metric: before, not measured (preview library, no baseline
  instrumented). Per phase: green unit tests for pure logic and a
  runnable sample for audible behavior, per each phase doc's Check line.
  Record the actual effect in the phase doc when it lands.

This initiative was converted from the retired `docs/plans/vnext/`
per-slice workspace (index `README.md`, shared `SHARED.md`, per-slice
`PLAN.md`/`STATUS.md`/`slice.md`) into this structure. The conversion
resynced statuses with the shipped code: voice concurrency, 2D
positional SFX, user buses, bus unification, and named mix states are
all on `master` and documented in `CHANGELOG.md`; only the build-time
effects experiment remains. The retired tree's full text (evidence
base, ADRs with rationale, gates, verification standards, review
verdicts) is preserved in git history under `docs/plans/vnext/`.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused. The per-slice decision records carried into the phase docs were
renumbered into their phase's block (the original slice-file ID is
noted on each line); the initiative-wide ADR series below keeps its
ADR numbering, which predates the D/G blocks.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39
- phase-04: D40 to D49, G40 to G49
- phase-05: D50 to D59, G50 to G59
- phase-06: D60 to D89, G60 to G69

## Decisions (initiative-wide, ADR series)

Stable IDs `ADR-<n>`, kept from the retired shared doc; never
renumbered or relitigated without new evidence. Condensed here; full
rationale in git history (`docs/plans/vnext/SHARED.md`).

- ADR-1 - Evidence-ordered build: concurrency, then 2D spatial, then
  user buses, then the build-time effects experiment, each item cheaper
  and better-evidenced than the next. The maintainer's Nov 22, 2026
  reordering (buses before spatial) was a priority call, not new
  evidence against it.
- ADR-2 - No runtime DSP in core, ever; a managed mixer would make
  Duack the mixer graph the README refuses to be.
- ADR-3 - Effects are baked at build time, authored in C# POCOs plus
  offline DSP; the manifest maps cues to variants; runtime selects
  files by name.
- ADR-4 - No JSON authoring format; profiles are compile-checked C#.
- ADR-5 - Naming: runtime playback lives in adapters; build-time
  packages get build vocabulary (`Duack.Render`); the CLI verb ships
  with phase-04.
- ADR-6 - Bus effects are baked variants in replacement mode; a
  send/return emulation is a spike gated on the Gate 1 sync-offset
  test.
- ADR-7 - 2D positional audio is playback parameters (pan, per-instance
  volume), never DSP; music is never positional.
- ADR-8 - Where backends differ acoustically, the observable API stays
  identical and the difference is documented (the crossfade precedent).
- ADR-9 - Live mixing is web-only and unscheduled; its hard
  prerequisite is web music moving into the Web Audio graph.
- ADR-10 - Mix states are authored config, never captured runtime
  state; transitions ride the volume chain with one-pole smoothing;
  player settings layer over state targets.
- ADR-11 - Input seam rule: core accepts primitives, never engine
  types; engine-side wiring ships as duack-skills.
- ADR-12 - DSP provenance: no DSP package needed (Voltage-style public-
  domain algorithms are a few hundred lines of pure C#); a desktop
  managed mixing backend stays rejected regardless - the cost is
  owning the playback device, not the algorithms.

## Gates

- Gate 0 - the target user's prototype debrief (never yet held).
  Blocks the phase-04 trigger decision and any curve-preset re-tuning.
  The code he shares outranks every questionnaire answer.
- Gate 1 - the sync-offset spike: two same-buffer instances started the
  same frame on MonoGame and KNI, measured. Classifies send/return as
  reverb-class-only or kills it. May run standalone; it informs, never
  triggers, phase-04.
- Gate 2 - the cue-to-bus routing model. RESOLVED Nov 22, 2026: the
  maintainer adopted the default (per-cue argument, optional directory
  convention, contexts stay music-only) as a revisitable default.

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect.

- C1: no runtime DSP in core (ADR-2); every effect-shaped need routes
  to baked variants or to the web-only ADR-9 evaluation.
- C2: backend capability gaps are bridged by additive optional seams
  with a documented fallback (slot-only stealing, mono-centered
  positional playback), never by widening `ISfxBackend`/`IMusicBackend`
  (ADR-8 pattern).
- C3: audible acceptance is human listening on a named sample, judged
  by the worst moment; agents verify numeric claims only.
- C4: preview-breaking changes get a CHANGELOG entry linked from
  `duack-skills/MIGRATION.md` before they land.
- C5: debrief-tunable parameters (curves, concurrency numbers) are
  marked revisitable in the phase doc; Gate 0 re-tunes them.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason.

| Gap | Reason |
|---|---|
| Runtime DSP / live web mixing | ADR-2, ADR-9: unscheduled until Gate 0 shows a runtime-color need |
| Bus-targeted duck scenarios in the sample | Removed on the maintainer's PR-review call; stays unvalidated until a real project proves it |
| Per-bus player volumes | Player-settings store stays the music/SFX pair only unless the debrief says otherwise |
