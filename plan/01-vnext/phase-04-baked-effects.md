# Phase 04: build-time effects experiment

- Problem: a game wants ambient color (reverb tails, muffled menus)
  that Duack cannot give it at runtime, because core owns no sample
  data on either backend (ADR-2) - the last of the target user's four
  hand-rolled needs, and the weakest-evidenced one.
- Shape: a `Duack.Render` build-time package - C# effect profile
  builders (POCOs, ADR-4), offline DSP (biquads, convolution,
  ADR-12), rendered variants written next to sources and mapped in
  the manifest; runtime picks the variant file by name. Replacement
  mode first; send/return only if the Gate 1 spike passes.
- Caveats: C1, C3, C5.
- Done: gates cleared (Gate 0 shows a runtime-color need, Gate 1 run
  if send/return is attempted), renderer and authoring surface
  shipped with green tests and a human-heard A/B sample, skills doc
  and README tooling section updated.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: renderer output contains the expected tail (impulse-response
  tests), manifest mapping round-trips, byte-cost report accurate,
  determinism (same inputs, identical files), the compile-time-safety
  claim demonstrated in a test project, and the A/B sample heard by a
  human on both backends (C3).

## Pinned metric

Not started; no baseline exists. Target: the acceptance suite above
green, plus a per-profile byte-cost report the game dev can read
before shipping variants per platform.

## Work

Held off for now (preview.6 shipped). Blocked: dormant until Gate 0 (or
another user) provides positive evidence of a runtime-color need (C1).
The Gate 1 sync-offset spike may run standalone at any time; it informs,
never triggers, this phase. Issues are filed for these boxes when the
phase starts.

- [ ] Authoring: `EffectsProfileBuilder` POCOs; effect IDs come from a
  profile assembly shared between the build project and the game
  (typo = build error, not a silent dry cue)
- [ ] Renderer: reads `Content/Audio`, writes variants next to
  sources (WAV desktop SFX, OGG web tracks - the same split
  `duackcli convert` handles), per-platform variant skips and
  per-profile byte-cost report
- [ ] Runtime seam: `AudioConfigBuilder.WithBusEffect(bus, effectId,
  ...)`; cue resolution picks the variant file by name from the
  manifest
- [ ] CLI orchestration (optional): a thin wrapper invoking the
  consumer's build project with incremental rebuilds keyed on input
  hashes; `duackcli init`-style scaffolding optional - the CLI
  orchestrates, never authors
- [ ] A/B sample (dry vs wet on an ambience cue) on both backends,
  human-verified

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- (none yet)

## Decisions and gotchas

Stable IDs from the D40-D49/G40-G49 block; none yet. The binding
decisions are initiative-wide: ADR-2, ADR-3, ADR-4, ADR-5, ADR-6,
ADR-12, and gates 0/1 in `../overview.md`.
