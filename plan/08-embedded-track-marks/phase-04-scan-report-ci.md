# Phase 04: scan report and CI failure contract

- Problem: scan findings are print-only; a CI run cannot fail on a
  misfiled track, and a code-only consumer has no report to read.
- Shape: role resolution and warning detection live in a component
  outside the CLI shell, exposing a ScanReport (per-cue resolved role
  and deciding source, warnings, ambiguity count); `duackcli scan
  --strict` exits non-zero on ambiguity and a machine-readable mode
  emits the report for CI annotation; code-only consumers call the
  same component with no CLI dependency.
- Caveats: C1 (warnings never classify), C5 (precedence chain), C9
  (report shape).
- Done: a fixture root with a misfiled long WAV fails `scan --strict`
  with a non-zero exit and a machine-readable report, and the same
  component answers a code-only consumer test without the CLI.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the
  contract; pulling in more drags stale state into the work.
- Check: `dotnet test` green in the CLI tool tests and
  `tests/Duack.Tests` (report shape, strict exit, code-only path),
  `python tools/plan_check.py` printing `pass`; the test run is the
  evidence, recorded on #207.

## Pinned metric

Before: classification unchanged by the report. Target for this
phase: the fixture-root ambiguity count is 1 with the misfiled
fixture and 0 with it removed, and the strict exit follows the
count. Record the actual effect here when the phase lands, including
regressions on the way.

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

- [ ] ScanReport component: resolved role, deciding source, warnings, ambiguity count (#207)
- [ ] duackcli --strict exits non-zero on ambiguity; machine-readable report output (#207)
- [ ] code-only consumer path test, no CLI dependency (#207)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- (none yet)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- (none yet)
