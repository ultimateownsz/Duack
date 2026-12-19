# Phase 01: duration warnings in scan

- Problem: a multi-minute song dropped into `SFX/` scans, converts, and
  loads as a sound effect with no signal anywhere; the setup docs do not
  cover the distinction.
- Shape: `duackcli scan` reads WAV headers for files in `SFX/`
  (data-chunk size over byte rate — header arithmetic, no decode) and
  prints one warning line per file above a threshold, alongside the
  existing unsupported-type warnings. OGG inputs get the same warning
  once a duration source exists (Ogg page scan or the tools tag
  library, C8).
- Caveats: C1 (warning only, never classification).
- Done: scan of a fixture root with a long WAV in `SFX/` prints the
  warning, and the manifest and cue sets are byte-identical with the
  warning code removed.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the
  contract; pulling in more drags stale state into the work.
- Check: `dotnet test` green in the CLI tool tests with a header-parsing
  fixture test, and `python tools/plan_check.py` printing `pass`;
  the test run is the evidence, recorded on #202.

## Pinned metric

Before: 0 tagged WAVs classify anywhere but their directory. Target for
this phase: no movement — this phase changes no classification (C1);
its effect is the warning line count on a misfiled fixture (1).

Landed effect: the misfiled fixture emits exactly one warning line
(95 s in SFX/), the short-SFX and long-track fixtures emit zero, and
the manifest assertions pin classification at its pre-warning state -
target met, no regressions on the way.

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

- [x] WAV header duration reader, test-first with fixture files (#202)
- [x] scan warns per long file in SFX, threshold as a named constant (#202)
- [x] manifest and cue sets asserted unchanged by the warnings (#202)
- [x] OGG/Opus duration for scan warnings, page-scan arithmetic or tools reader (#202)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- `duackcli scan` warns about audio in SFX/ at or above 30 s from header arithmetic (#202)
- WAV chunk-size duration reader and OGG page-granule walk (Vorbis + Opus), test-first (#202)
- Warnings never reclassify: manifest and cue sets byte-identical with the code removed (#202)
- Threshold is the named constant `AudioDuration.SfxDurationWarningThreshold` (#202)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D10: the threshold is 30 s, published as the named constant
  `AudioDuration.SfxDurationWarningThreshold` - long enough that no
  legitimate one-shot clears it, short enough that every misfiled song
  does.
- G10: a truncated OGG page read as clean EOF and reported a silent
  zero duration; the page walk now fails closed on a partial page
  header (caught test-first by the truncated-stream fixture).
- G11: an empty `.wav` in SFX/ has a supported extension, so the
  unsupported-type warning rightly stays silent and the duration reader
  warns about nothing - unwalkable headers never fail the scan.
