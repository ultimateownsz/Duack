# Phase 01: ship the zero-gain outcome member

- Problem: `PlayDetailed` says `Played` for a play that composed to zero and
  never reached a backend (#72's open question 3); the experiment
  (design/experiments/02-play-detailed-zero-gain.md, CI vehicle PR #137)
  adopted the distinct member as the honest report.
- Shape: `SfxPlayResult.MutedZeroGain` on the zero-gain branch of
  `SfxManager.StartVoice`, with the bool `Play` still true for it (shape A - no
  documented contract changes), `PlayAt` still null, the `ZeroEffectiveGain`
  event unchanged, and the one pinned caller that depends on the `Played`
  reading (the mute-floor pin) retargeted in the same change.
- Caveats: C1, C2.
- Done: the five outcome pins distinguish zero-gain from refusals and real
  plays, the mute-floor pin reads the new member, the changelog and the
  concurrency and spatial skills describe the outcome (the spatial skill's
  "stays `Played`" claim is corrected), `python tools/plan_check.py` prints
  `pass`, and CI is green on the PR.

## Context

- Do not load: other phases' plan files, the landed initiatives, or the
  experiment branch's code - this doc plus `../overview.md` and the verdict in
  `design/experiments/02-play-detailed-zero-gain.md` are the contract;
  shipping code is written fresh.
- Check: CI green (compile plus both suites) on the phase's PR per C1, and
  `python tools/plan_check.py` printing `pass`; the verdict lands as evidence
  on the PR and issue #72, never in this file.

## Pinned metric

Before: 1 pin touches the zero-gain outcome and it asserts the dishonest
`Played` reading (the mute-floor pin). Target for this phase: 5 - the distinct
outcome on `PlayDetailed`/`LastPlayResult`, the preserved bool `Play`, the
`PlayAt` null interplay, the contract-whole pin (event, no backend call, no
slot), and the retargeted mute-floor pin. Record the actual effect here when
the phase lands.

Landed 2026-12-02 (#72, PR #139): 5 pins - four in `SfxZeroGainOutcomeTests`
(the contract-whole pin, the preserved bool `Play`, the `PlayAt` null
interplay, and the real-play disambiguation) plus the retargeted mute-floor
pin in `SfxPositionalTests`. Red evidence is CI run `46863100705` (the
mute-floor pin failing with `Expected: Played / Actual: MutedZeroGain`);
green on the PR head since (runs `46931330399`, `46987367509`).

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

- [x] Ship `SfxPlayResult.MutedZeroGain` with the bool `Play` contract
      preserved, pinned test-first: the distinct outcome, the preserved
      bool, the `PlayAt` interplay, and the retargeted mute-floor pin (#72)
- [x] Record the change in `CHANGELOG.md`, the concurrency skill, and the
      spatial skill (its "stays `Played`" claim is now wrong) (#72)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D10: shape A (`MutedZeroGain`, bool `Play` preserved) over shape B (bool
  goes false) and the conscious keep, adopted from the experiment verdict
  (PR #137 evidence on #72): B costs a documented `Play` contract change for
  every caller relying on true and buys honesty in a bool that already
  delegates detail to the `ZeroEffectiveGain` event; the keep is free but the
  dishonesty stays.
- (G range G10 to G19 unused)
