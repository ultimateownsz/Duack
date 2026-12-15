# exp: 10-two-worlds-beatmatch-puzzle

Question: can Duack's live mix state drive gameplay on both heads — platform
solidity gated by per-frame crossfade-progress readback, duck sources pushing
the fade back mid-transition, and a final beatmatch riddle — given that the
music backends expose either a live per-frame pitch nudge on the playing voice
(the live variant) or pre-authored pitch-shifted playlist entries (the authored
variant), with no new engine surface added to make it work?

Criteria, measured on one small two-room prototype running on the desktop head
and the KNI web head:

- Crossfade progress is queryable every frame at 60fps on both heads, and
  gating tile solidity on it (solid above 70% toward world B) is playable —
  no perceptible lag between the heard fade and the seen geometry.
- The duck meter (music ducked by an SFX cue) visibly pulls the effective
  fade back toward world A while a duck is active, on both heads, matching
  the README's ducking contract (`Ratio`, attack, hold, release).
- Beatmatch riddle: either the playing voice accepts a smooth per-frame
  pitch/tempo nudge (live variant), or a track shipped in 2-3 pre-authored
  pitch-shifted variants as playlist entries lets the player *choose* the
  lock and crossfade to the equal-power midpoint (authored variant). The
  authored variant counts as a pass: no new API is the point.
- Identical fade timing in Chromium and Firefox (the crossfade parity work)
  is confirmed by ear on the web head with the mid-ramp jump.
- Evidence: the branch, a per-criterion pass/fail line here, and one short
  screen capture of the midpoint hold on each head if the answer is yes.

Time box: one afternoon - one two-room level, one spike per backend seam,
one run per head per browser.

Result: open.

## Positioning on adoption

If adopted, the sample ships as the second marketing beat after the Crossfade
demo, and the plan initiative spawned from this doc carries this positioning
verbatim:

- **The Crossfade demo = "hear the knobs."** Live demo, first beat, already
  shipped: watch the playlist sequence, A/B durations, ride the master
  volume slider.
- **The puzzle sample = "play the knobs."** Second beat, working title
  *"Duack: Two Worlds, One Mix"* - one line: *"the crossfade is the puzzle."*
  Rooms 1-3 are pure crossfade traversal (fading between worlds A and B to
  solidify ledges, duck hazards pulling the fade back); the final riddle
  gate opens only when the two world tracks are beatmatched at the
  equal-power midpoint. Zone fades (the endless-runner idea) fold in as the
  biome fade between rooms, not as a separate sample.
- Out of scope even on adoption: a full DJ deck UI, free-tempo sync with
  beat grids, and rhythm-style accuracy scoring. Those are middleware
  territory - exactly what Duack says it is not.

If the live-pitch check fails and the authored variant carries the riddle,
the positioning line stays the same; only the in-game interaction changes
(choose-then-crossfade instead of nudge-and-hold).
