# Phase 02: the hoarde arena

- Problem: the portfolio's first playable game sample does not exist - the
  arena replaces the button-only concurrency demo with real gameplay, so
  voice limits, cue variation, and the on-screen active-voice counter are
  proven under wave pressure instead of a button burst (#156).
- Shape: an engine-free sample core with headless gameplay pins, desktop
  and web heads over the shared host, placeholder-rectangle rendering, and
  the concurrency sample's pixel-glyph HUD salvaged out before that
  project is removed in its own change.
- Caveats: C1, C2, C3, C4, C7, C8, C9.
- Done: all three boxes ticked with their `qa` verdicts good, both heads
  playable, the concurrency sample removed, and the pinned metric moved.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, the `qa` verdict
  on each PR diff, and the headless pins green in CI; evidence lands as
  comments on the boxes' issues, never in this file.

## Pinned metric

Before: 0 of 5 portfolio samples (phase-01's record). Target for this
phase: 1 of 5 — the hoarde arena, building on both heads with headless
gameplay pins in its engine-free core, enforced by the sample test
projects the CI build runs. Record the actual effect here when the phase
lands, including regressions on the way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of the ones that exist. Every tick lands in the same commit as
the work it describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the phase name; the issue holds
the problem, acceptance criteria and repro; this file holds the status.
End every implementing commit with a `Refs: #N` footer so
`git log --grep '#N'` gives the exact set to review, document, or revert.
Review verdicts and listening results go in issue comments as evidence,
never as status.

- [x] the hoarde arena runs wave gameplay on both heads from an engine-free
  core with placeholder rectangles and headless pins (#274)
- [x] voice limits, kill-cue variation through the bag, and the visible
  active-voice counter ride the pixel-glyph HUD salvaged out of the
  concurrency sample (#275)
- [ ] the concurrency sample is removed in its own change after the arena
  proves both heads (#276)

Gameplay-driven mix states (#171) and the audio-tweaks upgrade menu
(#173) are later phases of this initiative, written just before they
start; they are not this phase's scope.

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- Added the hoarde arena sample (`samples/HoardArena/`), the portfolio's first playable game: wave gameplay on desktop and web heads from one engine-free core, the wave-clear/next-wave seam pinned headlessly (#274)
- Added kill cues drawn from an authored marble bag and a visible active-voice counter under the global cap to the hoarde arena, on the pixel-glyph HUD salvaged from the concurrency sample (#275)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in
`../overview.md`, assigned in first-come order. The ID lands in both
files in the same commit as the work the decision describes.

- (none yet)
