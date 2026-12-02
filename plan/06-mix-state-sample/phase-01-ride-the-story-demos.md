# Phase 01: ride the story demos with the mix-state scenario

- Problem: #127's acceptance remainder - a runnable two-backend scenario with
  `ApplyState`/`TransitionTo` over the unified bus table while a crossfade
  plays - has a proven shape (experiment 03: no core gap) but no shipped
  sample code.
- Shape: the scenario rides the existing story demos on both heads. The
  shared demo mix (SampleAudio.BuildConfig) gains the "calm" and "combat"
  states over the fixed music/sfx buses and the ambience bus; a new
  engine-free `MixStateController` (Sample.Core) owns the state manager, the
  scene-to-state mapping, and the HUD readback line, so both heads provably
  play the same mix; the heads wire the director into their existing frame
  loop - overworld scenes hold "calm", the battle entry eases into "combat"
  while the battle-track crossfade plays.
- Caveats: C1, C2.
- Done: the director and its scene mapping are pinned headlessly by
  Duack.Sample.Tests (calm baseline, eased transition alive during the
  crossfade and settled after, composed gain reflecting the state factor),
  both heads carry the wiring and print the state HUD line, the changelog
  and the mix-states skill describe the runnable scenario,
  `python tools/plan_check.py` prints `pass`, and CI is green on the PR.

## Context

- Do not load: other phases' plan files, the landed initiatives, or the
  experiment branch's code - this doc plus `../overview.md` and the verdict
  in `design/experiments/03-mix-state-sample-feasibility.md` are the
  contract; shipping code is written fresh.
- Check: CI green (compile plus both suites) on the phase's PR per C1, and
  `python tools/plan_check.py` printing `pass`; the verdict lands as evidence
  on the PR and issue #127, never in this file. The listening session stays
  with the maintainer per C2.

## Pinned metric

Before: 0 headless pins cover the acceptance scenario. Target for this
phase: 5 - the authored states in the shared demo mix, the calm baseline,
the scene-to-state mapping, the transition alive during a crossfade with the
composed gain reflecting the state factor, and the settled end state.
Record the actual effect here when the phase lands.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

- [x] Ship the shared scenario - the demo-mix states and the
      engine-free `MixStateController` - pinned test-first by
      Duack.Sample.Tests (#127)
- [x] Wire both heads' frame loops to the director and print the state HUD
      line (#127)
- [x] Record the change in `CHANGELOG.md` and the mix-states skill (#127)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D10: the scenario rides the existing story demos rather than a new
  button-driven sample: the maintainer's non-interactive ruling (Nov 25
  round 3) is the demos' own contract, and the story already produces the
  exact acceptance beat - the battle entry switches tracks (a crossfade)
  at the same moment an eased transition into combat makes sense.
  (G range G10 to G19 unused)
