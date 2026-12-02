# 04-per-track-repeat: express "intro once, then loop the last track forever" with a per-track repeat flag

- Problem: the README's playlist section advertises a "track intro -> loop"
  pattern the current playlist modes cannot express. `PlaylistRepeatMode.Track`
  loops the *first* track forever (the intro replays, the loop never plays),
  `Off` stops after one pass, and `Playlist` replays the intro every cycle, so
  a documented flagship use case is inexpressible (#53).
- Tracking: #53
- Pinned metric: number of headless pins covering the intro-once-then-loop
  pattern and its interplays (`Next()` break, playlist-level `Off` precedence,
  `Bag` interplay, JSON round-trip) - 0 before this initiative, 5 after,
  enforced by the CodeOnly/JsonRoundTrip suites on CI.

The blocked design decision was resolved by the experiment
`design/experiments/01-playlist-repeat-shapes.md` (CI vehicle #134): shape A,
the per-track `PlaylistTrack.Repeat` flag, was adopted over shape B
(repeat-from-index mode) - one persisted property instead of an enum value
plus a property, no special cases, and it states the authored intent directly.
Shipping code is written fresh; nothing is merged from the experiment branch.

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
- C2: the flag must survive the source-generated `PlaylistJson` context
  with no hand-rolled converter and no reflection (the web head builds
  `IsAotCompatible`); any serialization change that needs a converter is a
  design regression, not a fix.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| No runnable sample demonstrates the pattern | Acceptance samples are queued behind the preview.6 release per the same hold as the spatial sample (#44); the pattern is headless-pinned instead, because the controller owns sequencing and the flag rides the existing `Repeat=Track` restart path on both heads. |