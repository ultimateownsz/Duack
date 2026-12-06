# Phase 01: sprite-loading spike

- Problem: every planned sample shares one unverified assumption - a KNI
  web head can decode a raw sprite-sheet PNG at runtime - because the
  samples ship no content pipeline, and the animation data format the
  loader must parse has never been inspected (#156).
- Shape: two spikes on `exp/` branches answer the two questions (PNG
  decode on the web head, the AnimationEditor wire format), the verdicts
  land in the experiment doc, and the loading recipe the samples share is
  recorded as a decision before any sample phase starts.
- Caveats: C1, C3, C4.
- Done: both experiment questions carry recorded verdicts with evidence
  comments on their issues, the raw-asset loading recipe is a recorded
  decision, and the sample phases are unblocked to write their docs.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, and the `qa`
  verdict on the PR diff; the spike run evidence lands as comments on
  #157 and #158, never in this file.

## Pinned metric

Before: 0 of 5 portfolio samples (the metric's own phase adds none -
this is the prerequisite spike). Target for this phase: hold at 0, with
the two questions resolved so the sample phases can move it. Record the
actual effect here when the phase lands, including regressions on the
way: a metric that went 41, then 38, then 34 counts as a success story,
not a failure.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of the ones that exist. Every tick lands in the same commit as
the work it describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits,
never the phase name; the issue holds the problem, acceptance criteria
and repro; this file holds the status. End every implementing commit with
a `Refs: #N` footer so `git log --grep '#N'` gives the exact set to review,
document or revert. Review verdicts and listening results go in issue
comments as evidence, never as status.

- [ ] exp branch proves the KNI web head decodes sprite PNGs via
  `Texture2D.FromStream` (#157)
- [ ] pin the AnimationEditor `.achj` wire format the sample loader
  reads (#158)
- [ ] record the raw-asset loading decision the verdicts support (#156)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in
`../overview.md`, assigned in first-come order. The ID lands in both
files in the same commit as the work the decision describes.

- D10: no sprite/animation manifest. The AnimationEditor maintainer's
  guidance settles it: files added to the project *are* the manifest
  when the game names them at compile time, so samples list their
  `.achj`/PNG files directly (project entries plus a constants file)
  and load them by name; the audio manifest stays audio-only, because
  cue enumeration there is a runtime concern the browser cannot answer
  by itself.
