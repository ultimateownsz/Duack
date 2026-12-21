# Phase 02: the per-sample layout

- Problem: the samples share one flat `Duack.Sample.Core` and two shared
  heads, so a new platform (Android, iOS) or a new engine reaches into
  projects every other sample builds against — exp 15 measured it
  (#240): a mock third head on the flat concurrency sample could only
  reach the shared core, while the identical head on the restructured
  crossfade sample touched nothing outside its own directory.
- Shape: every sample owns a directory holding its engine-free core
  plus one project per platform head, with genuinely shared plumbing
  (`ControlFocus`, `BmFont`, `SampleHud`, the mix-state controller)
  staying in the shared core, referenced — not copied. The crossfade
  restructure ships from the evidence branch as a landing change
  (#248), the story demos and the concurrency sample follow (#249),
  the desktop crossfade head proves the "new head = one project" claim
  on a real engine (#250), and the explicit CI web build plus schema-2
  manifests for every sample land with the layout (#229, #247) — the
  deferred register's reopening condition for the CI build is this
  phase, by design.
- Caveats: C1, C2, C3.
- Done: every sample lives in its own directory with its own core and
  per-head projects, both story-demo heads and the crossfade heads
  (web + desktop) build in CI with every pin green, the Pages
  deployment publishes the crossfade web head, every checked-in
  manifest is schema 2, and the explicit CI build step compiles the
  per-sample web heads. Metric: 3 of 3 samples in the per-sample layout (crossfade, story, concurrency); no regressions on the way - every box landed as a rename-or-add change with CI green and the maintainer's playable pass.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, and the `qa`
  verdict on each landing PR; the exp 15 evidence stays on
  `exp/per-sample-layout` and #240, never re-litigated here.

## Pinned metric

Before: 0 of 3 samples in the per-sample layout (crossfade's shape
exists only on the evidence branch). Target for this phase: 3 of 3
(crossfade, the story demos, the concurrency sample), plus the
initiative metric's contract unblocked into the per-sample cores.
Record the actual effect here when the phase lands, including
regressions on the way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of the ones that exist. Every tick lands in the same commit as
the work it describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits,
never the phase name; the issue holds the problem, acceptance criteria
and repro; this file holds the status. End every implementing commit
with a `Refs: #N` footer so `git log --grep '#N'` gives the exact set
to review, document or revert. Review verdicts and listening results
go in issue comments as evidence, never as status.

- [x] ship the crossfade restructure as a landing change from the
  evidence branch — the sample core, the web head, the schema-2
  manifest, mock heads excluded (#248)
- [x] restructure the story demos and the concurrency sample into
  per-sample directories with their own engine-free cores, shared
  plumbing referenced, not copied (#249)
- [x] add the desktop crossfade head — one project inside
  `samples/crossfade/`, no core changes, keyboard + gamepad (#250)
- [x] re-land the explicit CI web build against the per-sample web
  heads and regenerate every checked-in manifest to schema 2 (#229,
  #247)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- The crossfade sample moved to `samples/crossfade/` with its own engine-free core beside the KNI web head - behavior and the published demo unchanged (#248)
- The explicit CI web build re-landed per #229's ruling: a named step compiles the crossfade web head - the showcase - by path, because solution membership alone is not the contract; the story web head stays out of the step on the same ruling (it is a solution member, so the solution build still compiles it). Both checked-in manifests were already schema 2 by the time the box landed, so the regeneration half was a stale TODO, retired (#229, #247)
- The story demos and the concurrency sample moved into their per-sample directories - `samples/story/` (the engine-free `Duack.Sample.Story.Core` with the story frames, demo mix, mix-state controller, and HUD text, beside the desktop and web heads) and `samples/concurrency/` - with the shared core keeping the BmFont stack, referenced not copied, and behavior unchanged (#249)
- The desktop crossfade head landed: one project inside `samples/crossfade/` over DesktopGL adapters with a Gum Forms card mirroring the web page, the sample's own engine-free focus model driving keyboard + gamepad (ring highlight, A activates, right stick = volume), and the documented equal-power overlap restored by authoring the outgoing fade at the full window - the crossfade-specific pieces (focus model, meter math) moved from the shared core into the sample's own core, and Stop is an explicit-zero teardown because the authored fades otherwise turn Stop into a slow fade (#250)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in `../overview.md`,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- **D20** - The story core owns the mix-state controller, the HUD text, and the demo
  mix, not just the story frames: the mix-state controller calls `SampleAudio`'s bus
  readback and the HUD captions a `StoryScene`, so they cannot stay in the shared core
  without the shared core reaching into one sample's types. The phase's shape line named
  them shared plumbing before the dependency was measured; the shared `Duack.Sample.Core`
  keeps the genuinely shared BmFont stack. Same direction as the crossfade core taking
  its focus model and meter math (#250).
- **D21** - Restructure first, redesign later: the per-sample move lands before any
  sample-quality work. The move is the cheap, CI-verified part (exp 15's measurement),
  and the directory is what makes the later redesign land as small per-sample iterations
  - the crossfade rounds proved it - instead of one big restructure-plus-redesign
  changeset. The maintainer chose this over waiting.
