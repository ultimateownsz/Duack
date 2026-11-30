# Phase 03: docs-ship

- Problem: the December preview publishes packages with no IntelliSense at
  all — no shipped project emits an XML doc file, so the doc contract is
  never compiler-checked and the api-reviewer audit is blocked on exactly
  this (findings 1 and 2, recorded 2026-11-30 in
  `docs/plans/vnext/REVIEWS.md`).
- Shape: `GenerateDocumentationFile` on the shipped projects (the three
  library packages; the CLI tool package joins the set, D31), a CI
  step that packs them and asserts each nupkg carries a non-empty
  assembly-named `.xml` (the initiative's pinned metric made mechanical), and
  the audit's missing-doc list closed with `<inheritdoc/>` where the owning
  interface carries the contract, real prose where none does.
- Caveats: C3 (this environment lacks the .NET SDK — build, pack and trim
  evidence comes from CI and is recorded on the issue).
- Done: the three nupkgs each carry a non-empty XML doc file, asserted by
  CI; every member on the audit's missing-doc list is documented; the
  changelog entry lands; `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files, `docs/plans/vnext/`, or the
  landed initiatives — this doc plus `../overview.md` is the contract.
- Check: the `qa` verdict on the PR diff per the plan-phase PR gate
  (AGENTS.md), recorded in `docs/plans/vnext/REVIEWS.md`, and
  `python tools/plan_check.py` printing `pass`.

## Pinned metric

Before: undocumented public members in packed output — effectively the
whole shipped surface (no project generates an XML doc file, so nothing
is visible to IntelliSense; the compiler cannot even warn). Target for
this phase: 0 undocumented public members in packed output, enforced by
the new CI step asserting each of the three nupkgs carries a non-empty
`<PackageId>.xml`. Record the actual effect here when the phase lands.

Landed 2026-11-30 (#104, PR #105): all three nupkgs carry a non-empty
XML doc file (CI run `46506591963`, evidence recorded on the issue per
C3), and the CS1591 count in the build log is 0 at the final head
(run `46508485178`; re-verified at `6f80ae1`/run `46510544131`
with the CLI package in the set, D31) — 0 undocumented public
members holds mechanically, not by sampling; the audit's blocker (XML
doc completeness) is resolved. On the way the check itself failed twice
honestly: once on a workflow-YAML quoting bug in the step name, once
on the multi-TFM `lib/<tfm>/` path — both fixed and logged on the
issue.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits,
never the slice or phase name; the issue holds the problem, acceptance
criteria and repro; this file holds the status. End every implementing
commit with a `Refs: #N` footer so `git log --grep '#N'` gives the
exact set to review, document or revert. Review verdicts and audit
evidence go in issue comments as evidence, never as status.

- [x] Set `GenerateDocumentationFile` on the three shipped projects
      (`Duack`, `Duack.MonoGame`, `Duack.KNI`) so pack emits an `.xml`
      beside the assembly (#104)
- [x] Add the CI step that packs the three projects and asserts each
      nupkg carries a non-empty `<PackageId>.xml` — the pinned metric,
      failing on master where no xml is emitted (#104)
- [x] Close the audit's finding-2 list: docs on `MusicManager.IsPaused`
      and `Stop(float?)`, `KniMediaPlayerHost`, `WebPlayerSettingsStore`,
      `FilePlayerSettingsStore.Save/Clear`, `InMemoryPlayerSettingsStore`,
      `SoundEffectAudioInstance` members — `<inheritdoc/>` where the
      owning interface carries the contract (#104)
- [x] Record the CI build/pack evidence on the issue (C3) and tick the
      boxes, with the changelog entry landing in the same commit (#104)
- [x] Close the compiler's full CS1591 list (31 members the audit's
      sample didn't enumerate — the WebAudio interop surface, backend
      ctors, `CuePlay`, `MediaEndState`, the settings-selector branch,
      the diagnostics sinks, and the readbacks), so the pinned metric's
      0-undocumented holds mechanically, not by sampling (#104)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D31: the CLI package joins the IntelliSense set — the tool ships on
  NuGet too (release-cli.yml), its public surface (loudness analyzer,
  alias facades) is real API, and any consumer referencing the tool
  package gets IntelliSense. The pinned metric's denominator grows
  from three shipped projects to four; the CI check asserts the tool's
  assembly-named `duackcli.xml` under the PackAsTool layout.
- G30: a multi-TFM nupkg stores the XML doc file per target at
  `lib/<tfm>/<PackageId>.xml`, not at the package root — a CI check
  extracting `<PackageId>.xml` from the root misses it and fails
  green code; the check accepts both locations. And the same phase-02
  lesson bit a workflow file: a colon-plus-space inside an unquoted
  YAML step name breaks the whole workflow before any job starts.
