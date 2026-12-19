# Phase <NN>: <slug>

- Problem: <the slice of the initiative's problem this phase resolves;
  not the initiative's problem restated>
- Shape: <the intended shape of the resolution, two or three lines>
- Caveats: <cite C1, C2, and so on from ../overview.md, or "none">
- Done: <what must be true for the index row to say Landed>

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the
  contract; pulling in more drags stale state into the work.
- Check: <the phase's checking act, named concretely — the `qa` verdict
  on the PR diff, `python tools/plan_check.py` printing `pass`, human
  listening on a named sample — and where the verdict lands as
  evidence: the PR comment and the tracking issue, never this file>.

## Pinned metric

Before: <value, and where it comes from>. Target for this phase:
<value or direction>. Record the actual effect here when the phase
lands, including regressions on the way: a metric that went 41, then 38,
then 34 counts as a success story, not a failure.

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

- [ ] <step> (#N)
- [ ] <step> (#N)

## Shipped notes

One line per ticked box, written in the same commit as the tick. The
line is changelog voice - what a person upgrading reads, user impact
first: `Added fade-out curve options to crossfades (#123)` - or the
marker `internal (#124)` when the user notices nothing. The issue
number is copied from the box, never recalled from memory. This is not
a changelog: no version headings, no dates, no release grouping, no
prose beyond the one line. The docs-writer compiles the user-facing
lines into `CHANGELOG.md` at QA and skips `internal` lines;
`tools/plan_check.py` fails a ticked box without its line here, and a
changelog section inside a plan or design doc is a finding, not a
feature.

- (none yet)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- (none yet)
