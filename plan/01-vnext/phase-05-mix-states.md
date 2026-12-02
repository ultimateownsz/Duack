# Phase 05: named mix states

- Problem: a game could not author named mix identities (peace, combat,
  low-health) over the same buses and move between them - ranked the
  single highest-value missing mix feature in the gap analysis.
- Shape: authored per-bus target vectors in `AudioConfigBuilder`
  (`WithMixState`), a standalone `MixStateManager` applying states
  instantly (`ApplyState`) or easing them (`TransitionTo`) with
  one-pole smoothing and crossfade-style telemetry; state targets are
  a multiplicative factor layer over the authored bus volumes
  (ADR-10).
- Caveats: C3, C5.
- Done: the authored-state core on `master`, changelogged and pinned by
  tests; the two-backend sample and human listening ride the open
  acceptance issue.

## Context

- Do not load: other phases' plan files, superseded history, or the
  retired `docs/plans/vnext/` tree - this doc plus `../overview.md`
  is the contract.
- Check: `dotnet test Duack.slnx` green (`MixStateTests` pins the
  one-pole formula, composition order, slider survival, per-mixer
  baselines); the two-backend sample (calm field to combat area, a
  state transition while a crossfade runs) heard by a human on both
  heads, judged by the worst moment (C3). Verdicts land as evidence
  comments on the acceptance issue; status lives here.

## Pinned metric

Before: no state surface. Landed: the mix-state suites green, plus a
dogfooded consumer fix found in the wild - `TransitionTo` captured
starting volumes from the first mixer only, so a transition toward a
bus on the second mixer eased from the wrong baseline; pinned upstream
by `MixStateTests.TransitionTo_EasesEachMixerFromItsOwnCurrentVolume`.
The volume-write contract also regressed before it got better: state
targets first overwrote authored bus volumes (last-writer-wins against
a hot slider), then became the multiplicative factor layer (#68) -
both effects recorded in `CHANGELOG.md` (#46, #68).

## Work

- [x] Core: `WithMixState` authoring, `AudioConfig.MixStates`
  (sanitized, clamped by `Build`), `MusicManager.Buses`,
  `MixStateManager` with `ApplyState`/`TransitionTo`/`IsTransitioning`
  telemetry (#46)
- [x] Multiplicative state-factor layer: `BusMixer.SetStateFactor`/
  `StateFactorOf`, `effective = master x bus x state factor x duck x
  fade`; a hot slider write mid-transition survives (#68)
- [x] Interrupted transitions report a null `FromState`; unknown
  states report loudly via `UnknownState`, never fall back (#60)
- [x] Finish acceptance: two-backend sample and human listening on
  both heads, judged by the worst moment (#127)

## Decisions and gotchas

Stable IDs from the D50-D59/G50-G59 block; original slice-record IDs
in parentheses.

- D50 (D1) - Standalone `MixStateManager`, not a manager surface: the
  state crosses both managers, and the constructor-free shape keeps
  the existing constructor surface frozen; the game's existing
  per-frame `Update(dt)` loop advances it.
- D51 (D2) - A state writes both mixers, every write reaches all of
  them; a transition's starting values are captured PER MIXER, so
  each mixer eases from its own audible baseline (D13's two-mixer
  shape respected, dogfood-pinned).
- D52 (D3) - Duration-mapped one-pole tau: `g(t) = target + (start -
  target)e^(-t/tau)` with `tau = duration / ln(1/eps)`, eps = 1e-4,
  evaluated in absolute closed form from the captured start - the ease
  settles exactly at its stated duration with honest telemetry.
  Revisitable as taste until the Gate 0 debrief (C5).
- D53 (D4) - A state is a target vector, not a snapshot: buses a state
  does not name keep their current volume; player-settings overlays
  clone `MixStates` rather than reference them.
- D54 (D5) - Unknown states report loudly, never fall back
  (`ApplyState`/`TransitionTo` return false and raise `UnknownState`)
  - the `BusFellBack`/no-silent-failure principle applied to states.
- D55 (D6, superseded by #68) - Transitions first wrote per-frame
  `SetBus` through the existing authoring surface; superseded by the
  factor layer (#68): the state layer writes only the per-bus factor,
  the slider writes the authored bus volume, and both compose
  multiplicatively - pinned by
  `TransitionTo_SliderWriteDuringTransitionSurvives`. Authored state
  values are factors ("multiply the music bus by 0.4"), not
  replacements; preview-breaking, changelogged (C4).

Known limitations: `MixStateManager.Update` expects the same unscaled
frame delta the managers get, unenforceable from core; a state writes
both mixers, and an externally hand-diverged mixer is eased from its
own baseline, not re-converged through the first (D51).
