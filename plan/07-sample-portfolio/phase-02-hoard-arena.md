# Phase 02: the dungeon game — game feel first

- Problem: the portfolio's first playable game sample must actually be a
  game: the wave-shooter cut (#274/#275, reverted) proved an audio showcase
  wearing a gameplay skin is not one. The maintainer's redirect
  (2026-12-21, #282's supersession): build the fun first — game feel on
  placeholder rectangles or LDtk rooms — and layer Duack's audio once the
  game is fun (#171 stays the reference for that layer).
- Shape: a top-down dungeon crawler (maintainer's pick over the
  side-view platformer) in `samples/Dungeon/` (working name), per-sample
  ownership like Story/Crossfade: movement + dash, camera, hit-stop,
  squash & stretch, particles, then LDtk rooms with Dead Cells room
  pacing. The deepnight GameFeelDemo is the technique reference; the
  Dead Cells hybrid article is the level-design reference; RogueSharp's
  room/FOV systems are ideas only.
- Caveats: C1, C2, C4, C8, C9.
- Done: the game-feel core and the LDtk rooms are landed and pinned, and
  the maintainer's play verdict says the placeholder game is fun — the
  gate the audio layer's phase (written next, just before it starts)
  hangs on.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, the `qa` verdict
  on each PR diff, the headless pins green in CI, and the maintainer's
  play session on the running game (evidence as comments on the boxes'
  issues, never in this file).

## Pinned metric

Before: 0 of 5 portfolio samples (phase-01's record). Target for this
phase: the dungeon game playable on both heads with headless pins — the
count moves to 1 of 5 when the maintainer's fun verdict lands. Record
the actual effect here when the phase lands, including regressions on
the way.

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
Review verdicts and play results go in issue comments as evidence,
never as status.

- [x] the dungeon game's game-feel core: top-down movement, dash,
  camera lookahead/lerp/shake, hit-stop, squash & stretch, particles —
  placeholder rectangles, every authored constant pinned headlessly (#286)
- [ ] the dungeon game loads LDtk rooms through the #230 spike's proven
  path: doors lock on entry and clear on the room's last kill, triggers
  fire the game's event hooks (#287)
- [ ] the maintainer's play verdict: the placeholder game is fun,
  recorded as evidence on the issues (#286)

The audio layer (the #171 mix states, voice limits, cue variation,
#173's upgrade menu) is a later phase, written just before it starts,
built on a game the maintainer has called fun. The reverted #275 scope
(PixelGlyphHud salvage, kill-cue bag, voice pins) re-lands there, nearly
as-is from squash commits `e4ba9f8`/`f43e37b`. The concurrency sample is
replaced only when the game is fun with its audio features (#276's
sequencing follows).

Re-order, maintainer call 2026-12-30: the audio phase (03) starts before
this phase's LDtk rooms box and before the play verdict — the verdict
box stays open, and the rooms box (#287) moves to after the audio layer.
The gate text above keeps its original shape; the index row carries the
re-order.

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- Added the dungeon sample's game-feel core: top-down walk + dash with i-frames, camera lookahead/lerp/shake, hit-stop, squash & stretch, and particles on placeholder rectangles, both heads, pinned headlessly (#286)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in
`../overview.md`, assigned in first-come order. The ID lands in both
files in the same commit as the work the decision describes.

- (none yet)
