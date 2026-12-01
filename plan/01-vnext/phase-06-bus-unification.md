# Phase 06: bus unification

- Problem: after phase-03, fixed and user volumes lived in two systems -
  dedicated master/SFX fields plus the bus table - so every volume
  write had two truths and the readback could not describe the mix.
- Shape: one flat `BusConfig` table for master/music/sfx and user
  buses, one resolver, unified readback (`BusView`), the `"sfx"` duck
  fold, and web per-bus gain nodes with startup warm-up; preview
  breaking, changelogged (C4).
- Caveats: C2, C3, C4.
- Done: the flat table, unified readback, duck fold, web seam, and
  five human listening rounds (no bleed, no truncation, warm start)
  all on `master`; every deviation from the original plan wording
  recorded here.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: `dotnet test Duack.slnx` green; human listening on both
  sample heads across five rounds (verdicts preserved in git history,
  `docs/plans/vnext/REVIEWS.md`), judged by the worst moment (C3).
  Status lives here.

## Pinned metric

Before: two volume systems, readback described nothing. Landed: full
suite green at closure, including the one-table transport, wrapper
compatibility, duck-fold, and full-loop no-bleed pins; listening
went five rounds before the verdict read good - each round's fix is
a row below (D67-D71).

## Work

- [x] One flat `BusConfig` table, one resolver, unified readback
  (`BusView`), the `"sfx"` duck fold, config-level wrapper
  compatibility, runtime constructor signatures unchanged (#36,
  merged via PR #37)
- [x] Web per-bus gain nodes: one persistent node per bus this backend
  actually plays, `SetBusVolume` across the bridge, startup
  warm-up (#36, merged via PR #37)

## Decisions and gotchas

Stable IDs from the D60-D89/G60-G69 block; original slice-record IDs
(F-Dn) in parentheses. Phase-03's D30-D34 stand unchanged.

- D60 (F-D6) - Config-level wrapper compatibility: `WithMasterVolume`
  and friends author into the bus table; dedicated fields removed
  rather than delegated.
- D61 (F-D7) - Runtime constructor signatures stay; the bus table
  reaches the managers through the existing transport.
- D62 (F-D8) - One table, same-instance transport: one truth while
  D61's transport still holds.
- D63 (F-D9) - Pre-registration lives in `AudioConfig.CreateDefaultBuses()`,
  not the builder.
- D64 (F-D10) - Dedicated volume fields removed, not delegated.
- D65 (F-D11) - Runtime seed stays behavior-identical until the mixer
  work item.
- D66 (F-D12) - `BusMixer` seeds the whole table (ctor re-typed;
  `BusView` gained `DuckRatio` later, compile-breaking, changelogged).
- D67 (F-D13) - Two mixer states, one table of volumes: one resolver
  landed as two mixer instances seeded from one table, forced by D61.
- D68 (F-D14) - Manager volume properties are thin delegating writers.
- D69 (F-D15) - `BusView` reads the duck ratio live at snapshot; D33
  holds - duck never embeds in bus state.
- D70 (F-D16) - The `ZeroEffectiveGain` fixed-path pin was already
  green under phase-03.
- D71 (F-D17) - The fold split landed across two commits: behavior-
  silent unification, then the audible duck fold.
- D72 (F-D18) - Honest subset: `ISfxBackend.Play` hands the adapter a
  single gain, so the web graph is per-bus for the buses it can
  resolve - the core seam is the blocker.
- D73 (F-D19) - One persistent gain node per bus this adapter actually
  plays.
- D74 (F-D20) - `SetBusVolume(bus, volume)` on three layers
  (`IWebAudioNative` contract change, changelogged).
- D75 (F-D21) - JS `setBusVolume` semantics: clamp [0,1],
  `cancelScheduledValues` plus a 3 ms ramp.
- D76 (F-D22) - No `music` node in this backend: it plays one-shots
  only; web music is the HTML audio element outside the graph (the
  ADR-9 prerequisite recorded, deliberately unscheduled).
- D77 (F-D23) - The "one mixer UI path" is the shared readback helper
  (`DescribeBuses` per scene switch), not shared key handlers.
- D78 (F-D24) - The web seam is wired at the `sfx` bus only.
- D79 (F-D25) - The desktop path is arithmetic-only; no web seam.
- D80 (F-D26) - Bus-targeted ducks stay out of the sample (maintainer
  call); the `"sfx"` fold is pinned in core tests only.
- D81 (F-D27) - Maintainer ruling: no cue survives a screen switch -
  the classic one-shot-bleeds-over-scene-load complaint; a beat's cue
  never shares its frame with a switch.
- D82 (F-D28) - D81 extended to every entry beat: each cue fires on
  its old screen, every switch frame loads clean; a full-loop pin
  asserts no frame ever mixes a cue with a switch.
- D83 (F-D29) - The demo heads are non-interactive: the samples
  auto-play; keyboard branches removed from both heads.
- D84 (F-D30) - No truncation either: cues must play out naturally;
  beats are sized asset plus `BeatTailSeconds` (0.1 s), pinned
  red-first against the shipped WAV headers.
- D85 (F-D31) - Warm the web head's audio at startup: SFX buffers
  decode at startup (a Dispose leak fixed via `ReleaseAllBuffers`),
  and tracks warm by fetching every track URL into the HTTP cache
  right after the start gesture (`WarmHttpCache`); the residual first
  decode is by platform design.
- G60 - `ISfxBackend` has no completion telemetry, so sample beats are
  asset-sized (D84); event-driven switching needs the deferred
  per-playback-handles experiment (retired tree, git history).
