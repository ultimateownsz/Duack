# Phase 01: prerequisite spikes

- Problem: every planned sample stands on assumptions that have never
  been run - a KNI web head decoding raw sprite PNGs, the AnimationEditor
  wire format the loader must parse, gamepad input reaching the browser
  head, HUD text with no content-pipeline font, and the web SFX backend
  under a burst (#156).
- Shape: five spikes on `exp/` branches answer the five questions, the
  verdicts land in their experiment docs, and the shared recipes (sprite
  and animation loading, input, text, burst behavior) are recorded as
  decisions before any sample phase starts.
- Caveats: C1, C3, C4, C7, C8.
- Done: all five experiment questions carry recorded verdicts with
  evidence comments on their issues, the recipes the samples share are
  recorded decisions, and the sample phases are unblocked to write
  their docs.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, and the `qa`
  verdict on the PR diff; the spike run evidence lands as comments on
  the spike issues, never in this file.

## Pinned metric

Before: 0 of 5 portfolio samples (the metric's own phase adds none -
this is the prerequisite spike). Target for this phase: hold at 0, with
the five questions resolved so the sample phases can move it. Record
the actual effect here when the phase lands, including regressions on
the way: a metric that went 41, then 38, then 34 counts as a success
story, not a failure.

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

- [x] exp branch proves the KNI web head decodes sprite PNGs via
  `Texture2D.FromStream` (#157)
- [ ] pin the AnimationEditor `.achj` wire format the sample loader
  reads (#158)
- [ ] exp branch proves game controller input reaches the KNI web head
  (#160)
- [ ] settle HUD text rendering without a content pipeline font on both
  heads (#161)
- [ ] exp branch proves the web SFX burst holds under the voice limit
  (#162)
- [ ] exp branch proves direct-interop gamepad input reaches the game
  loop on the web head (#165)
- [ ] record the loading, input, text, and burst recipes the verdicts
  support (#156)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- internal (#157) - spike verdict with its evidence, nothing shipped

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
- D11: an experiment's verdict is the entry point to the work it
  unblocks. Every prerequisite spike lands its verdict in its experiment
  doc, and the issue that builds on it cites the doc the way the
  mix-state initiative cites its feasibility experiment - so a future
  fix or feature that reopens the same question starts from evidence,
  not from a fresh proposal.
- D12: HUD text is a committed BMFont text `.fnt` plus a PNG atlas, read
  by an engine-free parser and layout in `Duack.Sample.Core` and drawn
  per head as atlas quads - no content pipeline, no runtime font
  dependency, AOT-safe. The samples' user-facing strings live in the
  core (`SampleHud`) so the test suite pins the atlas against every
  character they use; the shipping atlas is KernSmith-generated, with
  `tools/GenerateSampleFont.py`'s output standing in until then (#161).
