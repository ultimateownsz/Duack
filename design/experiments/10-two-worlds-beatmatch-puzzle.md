# exp: 10-two-worlds-beatmatch-puzzle

Question: can Duack's live mix state drive gameplay on both heads — platform
solidity gated by per-frame crossfade-progress readback, duck sources pushing
the fade back mid-transition, and a final beatmatch riddle — given that the
music backends expose either a live per-frame pitch nudge on the playing voice
(the live variant) or pre-authored pitch-shifted playlist entries (the authored
variant), with no new engine surface added to make it work?

Criteria: measured on one small two-room prototype running on the desktop head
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

## Reviewed against the shipped Crossfade sample

Reviewed before running, to settle how adoption relates to the shipped
Crossfade sample:

- The progress-readback criterion is already demonstrated by the shipped
  sample: `Game1` exposes `IsTransitioning`, `TransitionProgress`
  (elapsed/duration clamped 0-1), and from/to track names per frame
  (`samples/Duack.Sample.Crossfade/Game1.cs:92-99`), over
  `MusicManager.TransitionElapsedSeconds` (`src/Duack/MusicManager.cs:87-98`).
  The prototype should not re-prove readback; the open question is only
  whether *physics gated on it* stays playable per frame.
- Web caveat: on the web head the transition is fade-out -> swap -> fade-in,
  so `TransitionElapsedSeconds` covers both phases and the progress curve is
  not the desktop overlap. Solidity gating must define the progress mapping
  per head up front, or the same room plays differently per head.
- Duck pull is game-side composition, not engine behavior: `DuckRatio`
  readback exists (`src/Duack/MusicManager.cs:71-78`), and a duck changes
  gain, not transition progress. "Duck pulls the fade toward world A" is the
  game combining `DuckRatio` with `TransitionProgress` - no engine surface,
  which strengthens the no-new-API premise.
- Coexistence, not replacement: if adopted, the puzzle game lands as its own
  sample *next to* the shipped Crossfade demo - the demo keeps both lives, the
  deployed GitHub Pages front-end and the locally runnable KNI sample, and
  remains the README's live-demo link. The game is the demo's sibling, showing
  what the crossfade feature does inside a playable context, not its
  successor. `Duack.Sample.Core` already holds the engine-free logic
  (`TransitionMeterDisplay` is test-pinned and headless) with thin heads, so
  the game sample can follow the same shape without touching the demo.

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

Result: Approved (maintainer decision, 2026-12-18, relayed by the
orchestration run): the two-worlds beatmatch puzzle is approved as the
portfolio's second marketing beat - "play the knobs" next to the
Crossfade demo's "hear the knobs" - and building it starts now. The
two-room prototype IS the experiment's run: its criteria above are the
acceptance measurement taken during and after the build (per-criterion
pass/fail lines on #156's evidence), not a gate that must pass before
work starts. Live-vs-authored pitch settles inside the build, with the
authored variant counting as the pass so no new API is the point.

Positioning amendments decided with the adoption (all decided regardless of
the spike's outcome):

- The shipped Crossfade demo is not refactored. When the puzzle sample lands,
  the crossfade demo retires from the showcase: its GitHub Pages deployment
  is disabled and the README's live-demo link moves to the game samples -
  the README showcases actual game samples using Duack's API from then on.
  The demo stays in the samples directory, runnable locally, with both its
  lives (overworld/battle), the HTML overlay (playlist, crossfade, master
  bus volume, the A/B enable box), and its gamepad support intact.
- The crossfade sample is the basis for the newer game samples: its HTML
  overlay pattern and gamepad wiring are what the game samples build on.
- A content pipeline for the samples is the next build target: agnostic,
  samples-directory-only (no new project, no engine change) - the same
  shape the audio work took - so the samples can showcase more of Duack.
  The samples it serves replace `Duack.Sample.Desktop`,
  `Duack.Sample.Web`, and `Duack.Sample.Concurrency`.
