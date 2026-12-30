# Duack Plan Index

This folder exists for work that will not fit in one pull request: a
feature arrives in several shippable steps, or a bug sweep runs until a
class of problem is gone. Everything else (a fix, a doc edit, a sample)
skips the plan entirely. If you can finish it in a sitting, plan.md does
not want to hear about it.

Layout:

    plan/
      plan.md                        <- routing only; phase content
      _templates/                       lives one level down, one file
        overview.md                     per phase; new initiatives and
        phase.md                        phases start as template copies
      <NN>-<initiative-slug>/
        overview.md
        phase-01-<slug>.md
        phase-02-<slug>.md

How it is worked:

- plan.md routes. Each phase gets one row: what, where its doc is, and
  what state it is in. Anything longer than a row is telling a story
  that belongs in the phase doc.
- An initiative starts as a copy of `_templates/overview.md` with the
  next free `<NN>-` id: the problem from the user's perspective, the
  pinned metric, the decision/gotcha ID ranges, and the cross-cutting
  caveats. Every phase is a copy of `_templates/phase.md`, written just
  before the phase starts, never long before: early plans are fiction by
  the time they are read.
- The checkboxes are the truth. When work lands, its box is ticked in
  the same commit. Work nobody planned gets a new box or a new phase,
  never quiet widening of the ones that exist. Phase work lists are
  stated as non-exhaustive.
- Every checkbox names its issue, created before the work starts:
  `- [ ] <step> (#123)`. Implementation commits end in `Refs: #123`, so
  `git log --grep '#123'` lists exactly the commits behind that box — the
  set to review, document or revert when a change proves wrong. The
  issue title follows Conventional Commits (`type(scope): <what it
  ships>`), never the slice or phase name. The issue holds the problem,
  acceptance criteria and repro; evidence goes in its
  comments. Status stays here.
- Decisions and gotchas keep stable IDs: `D<n>` and `G<n>`, ranges
  reserved per phase in overview.md. Cite D30; never cite "the decision
  in the other phase about X". An ID is never renumbered or reused.
- Each phase records its effect on the pinned metric in its phase doc,
  including phases that made it worse before it got better. The
  regressions are what make the metric credible.
- States are Not started, In progress, Blocked, Landed. A Blocked row
  states its blocker, because that is the row people scan first. Status
  changes are file writes, landed with the work they describe.
- Landed initiatives are not deleted. The folder stays as the answer to
  "why is this the way it is": every row showing Landed, the overview's
  gap table filled, and one epilogue paragraph appended to this index
  under the row block: what the finished feature does from the user's
  perspective. The epilogue is the only content the index ever holds.

## Initiatives

| Initiative | Phase | Doc | Status |
|---|---|---|---|
| 01-vnext | 01 | plan/01-vnext/phase-01-voice-concurrency.md | Landed |
| 01-vnext | 02 | plan/01-vnext/phase-02-2d-spatial.md | Landed |
| 01-vnext | 03 | plan/01-vnext/phase-03-user-buses.md | Landed |
| 01-vnext | 04 | plan/01-vnext/phase-04-baked-effects.md | Blocked (held off for now; preview.6 shipped — needs Gate 0 evidence of a runtime-color need before pickup) |
| 01-vnext | 05 | plan/01-vnext/phase-05-mix-states.md | Landed |
| 01-vnext | 06 | plan/01-vnext/phase-06-bus-unification.md | Landed |
| 02-working-contract | 01 | plan/02-working-contract/phase-01-contributing-split.md | Landed |
| 02-working-contract | 02 | plan/02-working-contract/phase-02-style-contract.md | Landed |
| 02-working-contract | 03 | plan/02-working-contract/phase-03-skills-versioning.md | Landed |
| 02-working-contract | 04 | plan/02-working-contract/phase-04-opencode-enforcement.md | Landed |
| 02-working-contract | 05 | plan/02-working-contract/phase-05-workspace-hygiene.md | Landed |
| 03-preview6-release | 01 | plan/03-preview6-release/phase-01-skill-contract-audit.md | Landed |
| 03-preview6-release | 02 | plan/03-preview6-release/phase-02-marketplace-skills.md | Landed |
| 03-preview6-release | 03 | plan/03-preview6-release/phase-03-docs-ship.md | Landed |
| 03-preview6-release | 04 | plan/03-preview6-release/phase-04-release-prep.md | Landed |
| 03-preview6-release | 05 | plan/03-preview6-release/phase-05-release-notes-pipeline.md | Landed |
| 04-per-track-repeat | 01 | plan/04-per-track-repeat/phase-01-ship-repeat-flag.md | Landed |
| 05-zero-gain-outcome | 01 | plan/05-zero-gain-outcome/phase-01-ship-zero-gain-outcome.md | Landed |
| 06-mix-state-sample | 01 | plan/06-mix-state-sample/phase-01-ride-the-story-demos.md | Landed |
| 07-sample-portfolio | 01 | plan/07-sample-portfolio/phase-01-sprite-loading-spike.md | In progress |
| 07-sample-portfolio | 02 | plan/07-sample-portfolio/phase-02-hoard-arena.md | In progress (re-specced to the game-feel-first dungeon game, #286/#287; the maintainer re-ordered 2026-12-30: the audio phase starts before the rooms box and before the play verdict — #287 and the verdict box stay open here) |
| 07-sample-portfolio | 03 | plan/07-sample-portfolio/phase-03-dungeon-audio.md | In progress (2026-12-30 scoping: the mix-states box #336 dispatched first, silent-first with the HUD readback; the two-web-heads box next — its issue is created just before it starts; the audio-content box rides the maintainer's files; #287 stays with phase-02/January 2027) |
| 08-embedded-track-marks | 01 | plan/08-embedded-track-marks/phase-01-duration-warnings.md | Landed |
| 08-embedded-track-marks | 02 | plan/08-embedded-track-marks/phase-02-embedded-track-classification.md | Landed |
| 08-embedded-track-marks | 03 | plan/08-embedded-track-marks/phase-03-tag-authoring.md | Landed |
| 08-embedded-track-marks | 04 | plan/08-embedded-track-marks/phase-04-scan-report-ci.md | Landed |
| 09-raw-asset-loading | 01 | plan/09-raw-asset-loading/phase-01-shared-contract.md | Landed (metric 3 of 3; the achj/achx order rode with the pins) |
| 09-raw-asset-loading | 02 | plan/09-raw-asset-loading/phase-02-per-sample-layout.md | Landed (the web-head CI box rode with it) |

02-working-contract, epilogue: a consumer or contributor pointing an
AI assistant at Duack now hands it one working contract - `AGENTS.md`
owns every rule a reviewer enforces, `CONTRIBUTING.md` stays the human
entry, the seven-law style guide trimmed to the four laws no other
rule owns governs consumer prose, every copied skill carries the
package version it verifies against with its own changelog and
migration notes, a fourth read-only reviewer audits public API
diffs, contested decisions get a command that forces structure, and
the plan workspace checks its own hygiene mechanically on every
docs-path change. Nothing breaks silently: the checks fail loudly,
the agents read the same contract the reviewer enforces, and a stale
skill copy lands on a changelog that says what to re-copy.

04-per-track-repeat, epilogue: a playlist can now hold one track in a
loop - the "track intro -> loop" pattern the README advertises is
authorable as written. Set a track's Repeat flag (or
PlaylistConfigBuilder.Track(..., repeat: true)) and the playlist plays
its tracks in order, then holds the flagged track forever; Next() skips
out of the loop, and a bag shuffle ignores the flag because the bag
owns order under shuffle. The flag rides the backend-agnostic
controller, so both heads and standalone playlist files (via the
source-generated JSON context) carry it with no converters.

05-zero-gain-outcome, epilogue: a play that composes to zero gain - a muted
bus, a silence duck, or a source at the positional mute floor - now reads
`SfxPlayResult.MutedZeroGain` from `PlayDetailed`/`LastPlayResult` instead of
claiming `Played`. The bool `Play` still returns true (reported, not refused),
the `ZeroEffectiveGain` event stays the event-side report, and no backend call,
limiter slot, or duck is touched: diagnostics can at last tell "played, but
silent" from "never reached a backend" without behavior changing underneath
anyone.

06-mix-state-sample, epilogue: the mix-state acceptance scenario #127 held is
now runnable on both heads: the story demos hold the authored "calm" state over
the field scenes and ease into "combat" while the battle-music crossfade plays,
driven by an engine-free `MixStateController` in the shared sample core, pinned
headlessly by the five `Duack.Sample.Tests` pins and readable on both heads' HUD.
The maintainer's listening session on desktop and web closed the acceptance
(#127), so the mix-state acceptance is done end to end.
