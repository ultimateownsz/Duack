# Phase 05: release notes pipeline

- Problem: the release workflow is about to tag preview.6 with a body it
  cannot use. `git-cliff` runs without a range, so even though the
  baseline tags exist it writes every release in project history into
  `release-notes.md`; the template has no version heading, date, or
  compare link; the skills changelog date is nested inside the main
  changelog step and disappears when that step finds no Unreleased
  section; and `Directory.Build.props` still names the already-published
  preview.5.
- Shape: render only the tagged delta, with a `## [<version>] - <date>`
  heading and a compare link; group bullets by scope, then changelog
  category; install git-cliff with the prebuilt installer action; move
  the two changelog promotions into one tested tool invoked by
  independent steps; bump the package version ahead of the tag.
- Caveats: C1, C2, C3.
- Done: the release body is the tagged delta with one version heading
  and one compare link, the skills changelog is dated even with no main
  Unreleased section, `Directory.Build.props` names 0.1.0-preview.6,
  promotion tolerates a missing skills file and a retry without
  duplicating a section, `python -m unittest discover -s tools/tests`
  passes, and `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files or landed initiatives — this
  doc plus `../overview.md` is the contract.
- Check: a `git-cliff --tag <temp tag> <previous>..<temp tag>` dry run
  against the preview.5 baseline, plus the `qa` verdict on the PR diff per
  the plan-phase PR gate (AGENTS.md). Record the dry-run output and
  verdict on issue #144, never here.
- Baseline tags `v0.1.0-preview.4` and `v0.1.0-preview.5` already exist
  and are pushed. They are verified, not recreated; moving a release tag
  would change every future delta. See G50 for preview.5's restored
  dated section.

## Pinned metric

Before: release-notes body - 0 version headings, 0 compare links, and
the whole project history from before `v0.1.0-preview.5` in the output
(an unbounded `git-cliff --tag` renders every release). Target for this
phase: 1 version heading, 1 compare link, and 0 bullets from commits
reachable from the previous tag. Enforced by the dry run named in
Context; its output and the verdict live on issue #144.

Landed 2026-12-03 (#144): 1 version heading, 1 compare link, and 0
bullets from commits reachable from `v0.1.0-preview.5`; the dry-run
output and verdict are on the issue.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

- [x] Make git-cliff emit only the tagged release's delta with a version
      heading, date, and compare link, and fetch full history/tags in
      checkout (#144)
- [x] Group release-note bullets by scope, then changelog category
      (#144)
- [x] Install git-cliff with `taiki-e/install-action@v2` instead of
      `cargo install` (#144)
- [x] Move changelog promotion into `tools/promote_changelog.py` and run
      the main and skills promotions as independent workflow steps
      (#144)
- [x] Bump `Directory.Build.props` to `0.1.0-preview.6` and keep
      `release.ps1` working when the version is already bumped (#144)
- [x] Record the existing baseline tags `v0.1.0-preview.4` and
      `v0.1.0-preview.5` as the release-note baselines (#144)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D50: `--tag` names the new release but still renders every release in
  the tag history unless a bound narrows it. Both `--latest` and an
  explicit `<previous>..<tag>` range work, but `--latest` means the
  newest tag, not the tag named by `--tag`, so a delayed preview.6 run
  overtaken by a preview.7 tag would render preview.7's notes. The
  workflow therefore uses the explicit range. Verified with git-cliff
  2.14.2: no bound rendered the whole history; the preview.5..preview.6
  range rendered only the preview.6 delta.
- D54: the package version is pre-bumped in this phase's PR rather than
  by `release.ps1` step 3. The invariant that the tagged commit carries
  the shipping version still holds: `release.ps1` detects the already-set
  version, skips the empty bump commit, and tags HEAD. AGENTS.md's
  release-bookkeeping paragraph and phase-04's context now name both
  paths, so the walk test does not find two answers.
- D51: `actions/checkout` must run with `fetch-depth: 0`; the default
  shallow checkout does not guarantee the previous tags or history, so
  the delta cannot be computed from it.
- D52: the template reads `RELEASE_DATE` from the environment (the
  workflow's UTC date, the same value the changelog promotion uses) and
  falls back to the commit timestamp for local dry runs. Otherwise the
  notes date and the promoted section's date can disagree when a tag is
  created on a later day than its commit.
- D53: promotion lives in `tools/promote_changelog.py` with
  `tools/tests/test_promote_changelog.py`, and each changelog has its own
  workflow step. A missing main `[Unreleased]` section is a no-op for
  that file, not a short-circuit for the skills date; a missing skills
  file is likewise a no-op. The main promotion is keyed on the version
  heading; the skills promotion skips an empty Unreleased body, so a
  retry (or a new date) cannot insert a duplicate or empty section.
- G50: `v0.1.0-preview.4` and `v0.1.0-preview.5` already exist and are
  pushed, so this phase verifies rather than recreates them. Preview.5's
  dated section was restored on master after the tag (a90d6fb), but the
  tag itself marks the release commit, which is what git-cliff uses as
  the delta baseline; retagging it would fold post-release commits into
  the wrong release.
- G51: adding `### Internal` to `[Unreleased]` exposed `release.ps1`'s
  category check, which knew only the six consumer-facing headings. It
  now accepts Internal, and an already-bumped version skips the empty
  bump commit instead of failing it.
