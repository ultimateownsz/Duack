# 06-mix-state-sample: the two-backend mix-state acceptance sample rides the story demos

- Problem: the named mix-state core is shipped and pinned (authored states,
  `MixStateManager` apply/ease, the multiplicative state-factor layer) but the
  acceptance remainder from the vNext plan never landed - a runnable
  two-backend scenario exercising `ApplyState` and `TransitionTo` over the
  unified bus table while a crossfade plays (#127).
- Tracking: #127
- Pinned metric: headless pins over the acceptance scenario (calm field,
  eased transition into combat alive during a crossfade, composed gain
  reflecting both, scene-to-state mapping) - 0 before this initiative, 5 after,
  enforced by the Duack.Sample.Tests suite on CI.

The scenario was proven feasible by the experiment
`design/experiments/03-mix-state-sample-feasibility.md` (CI vehicle PR #138,
never merged): the acceptance scenario runs end-to-end on the shipped surface
with no core gap. Its verdict shapes this initiative: the scenario rides the
existing story demos on both heads - the maintainer's non-interactive ruling
(Nov 25 round 3) means a button-driven sample would violate the demos' own
contract, so the story drives the states: the overworld scenes hold "calm",
and the battle entry switches tracks (a crossfade) while an eased
`TransitionTo("combat")` runs - the exact scenario the issue names. Shipping
code is written fresh; nothing is merged from the experiment branch.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: the sandbox has no .NET SDK, so red/green evidence comes from CI -
  the suite run on the phase's PR is the record, never a local assumption.
- C2: the human listening half of #127 stays the maintainer's - this
  initiative ships the runnable scenario and its headless pins, not the
  verdict; the `blocked` label on #127 comes off only when the sample
  lands and a listening session is scheduled.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| No button-driven standalone sample | The maintainer's non-interactive ruling (Nov 25 round 3, D10) keeps the story demos as the sample surface; the story already produces the acceptance beat. |
| No listening verdict in the plan files | C2: the listening verdict lives as evidence on #127, never in the plan files. |
| No library crossfade-default change | The demo's 3.5 s is an authored listenable window; the library default is #141's own one-sitting fix. |
