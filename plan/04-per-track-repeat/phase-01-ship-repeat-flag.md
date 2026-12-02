# Phase 01: ship the per-track repeat flag

- Problem: the intro-once-then-loop pattern #53 describes has a decided
  shape (the experiment verdict, CI vehicle #134) but no shipping code -
  the flag exists nowhere on master and the pattern stays inexpressible.
- Shape: `PlaylistTrack.Repeat` (bool) loops that one track on natural
  completion regardless of the playlist-level mode; `Next()` breaks the
  loop (a skip is an explicit request to move on, the `Repeat.Track`
  precedent); the flag is ignored while a `Bag` shuffle draws order, since
  the bag owns order under shuffle; `PlaylistConfigBuilder.Track` gains the
  flag so the README example is authorable in code.
- Caveats: C1, C2.
- Done: the pattern is pinned by the CodeOnly suite (intro plays once, the
  flagged track loops forever, `Next()` breaks the loop, the flag wins over
  playlist-level `Off`, the flag is ignored under `Bag`), the flag round-trips
  through `PlaylistJson` with no converter, the changelog, the playlists skill
  and the README playlist section describe it, `python tools/plan_check.py`
  prints `pass`, and CI is green on the PR.

## Context

- Do not load: other phases' plan files, the landed initiatives, or the
  experiment branch's code - this doc plus `../overview.md` and the
  verdict recorded in `design/experiments/01-playlist-repeat-shapes.md`
  (linked from #53) are the contract; shipping code is written fresh.
- Check: CI green (compile plus both suites) on the phase's PR per C1,
  and `python tools/plan_check.py` printing `pass`; the verdict lands as
  evidence on the PR and issue #53, never in this file.

## Pinned metric

Before: 0 headless pins cover the pattern. Target for this phase: 5 - the
canonical intro-once-then-loop pin, the `Next()` break, the `Off`
precedence, the `Bag` interplay, and the JSON round-trip. Record the
actual effect here when the phase lands.

Landed with #135 (merged 2026-11-30): 10 pins cover the five behaviors
- eight CodeOnly (the canonical pattern, `TrackCompleted` ordering
while the loop runs, the `Next()` break from the end and mid-playlist,
`Off` precedence, the `Bag` interplay, and the builder surface) plus
two JsonRoundTrip (code-built round-trip and a hand-authored
`repeat: true` file), all green in CI on the merge head; the metric
target of 5 was passed without a regression on the way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the slice or phase name; the
issue holds the problem, acceptance criteria and
repro; this file holds the status. End every implementing commit with a
`Refs: #N` footer so `git log --grep '#N'` gives the exact set to review,
document or revert. Review verdicts and listening results go in issue
comments as evidence, never as status.

- [x] Ship `PlaylistTrack.Repeat` on the controller and the builder, pinned
      test-first by the CodeOnly suite (intro once, loop forever, `Next()`
      breaks, precedence over `Off`, ignored under `Bag`) (#53)
- [x] Pin the flag's JSON round-trip through the source-generated
      `PlaylistJson` context, no converter (#53)
- [x] Record the change in `CHANGELOG.md`, the playlists skill, and the
      README playlist section (#53)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D10: shape A (`PlaylistTrack.Repeat`) over shape B (repeat-from-index),
  adopted from the experiment verdict (#134 evidence on #53): smaller on
  every measured axis - one persisted property vs an enum value plus a
  property, three controller lines with no special cases vs five plus a
  permanent manual-skip rule, the authored intent stated directly.
- (G range G10 to G19 unused)
