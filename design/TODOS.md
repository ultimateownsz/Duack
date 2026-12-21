# Small one-offs

Items too small for a plan initiative (a doc fix, a sample tweak, a
rename) that are not being done this minute. One line each. Done items
are deleted, not ticked: this is not a plan lane, and there is no state
to keep. If an item grows, it leaves this file for plan/ (it needs
phases) or design/deferred.md (it is a parked feature idea).

- Validate the samples' checked-in audio manifests in CI: regenerate with
  `duackcli scan` and fail on diff (or run `duackcli scan --strict`) against
  `samples/**/wwwroot/Content/Audio/audio-manifest.json`, so the committed
  audio files and the manifests the web heads load cannot drift apart (the
  CLI's preview.8 upgrade — role-tag classification, strict scan, scan-as-data —
  is otherwise only used at authoring time; #232's raw-asset initiative covers
  loading, not this gate). File the issue when picking it up.
- Both checked-in sample manifests (`samples/story/Duack.Sample.Story.Web` and
  `samples/Duack.Sample.Crossfade` wwwroot `audio-manifest.json`) are still
  schema_version 1: the duack-skills copies are current (all stamped
  preview.8; audio-library/cli/MIGRATION document schema 2), but a v1 manifest
  carries no per-cue entries, so a tag-classified cue would be probed at its
  role-conventional path and 404 on the web head (#203's additive entries
  exist precisely to fix that). Re-run `duackcli scan` on both audio roots to
  upgrade them to schema 2 - needs the .NET SDK, so it is a maintainer or CI
  step, not a sandbox one (09's caveat C1). File the issue when picking it up.

- Fix the CS8602/CS8604 nullable warnings in
  `tests/Duack.Tests/CodeOnly/AudioLibraryScanClassificationTests.cs` (lines 88, 103,
  119, 182, 204 — seen in the maintainer's preview.9 release run; pre-existing, test-only,
  non-fatal). Sweep them on master when the next preview lands, with the usual changelog
  line. File the issue when picking it up.

- Fix the hard-rule text in `AGENTS.md` that names the source-generated settings context:
  it lists `PlayerSettingsJson`, which does not exist - the actual context is the internal
  `PlayerAudioSettingsJsonContext` (`src/Duack/PlayerAudioSettings.cs:73`). One-line docs
  fix plus its changelog line; found by the 2026-11-30 api-reviewer audit
  (record preserved in git history, formerly `docs/plans/vnext/REVIEWS.md`).
  File the issue when picking it up.

- A sweep that removes public API must cover every compiled extension, not just `.cs` and
  `.md`: the #107 removal missed `.razor` (`Index.razor` kept calling the removed member,
  #115) and CI was blind to it because the web samples were not in `Duack.slnx`. They are
  now; if a Blazor-workload gap shows up in CI, the workload install becomes part of CI.
  Check any future removal against all sample extensions (`.razor` included).

- When the hoarder sample replaces the concurrency example, it ships with a
  web csproj and its own `audio-manifest.json` alongside the desktop head -
  the per-sample layout (phase-02, #249) makes that one project inside
  `samples/<name>/`, not a restructure. The concurrency sample being
  desktop-only is fine until then (maintainer ruling, #249 review).

