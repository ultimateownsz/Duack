# Small one-offs

Items too small for a plan initiative (a doc fix, a sample tweak, a
rename) that are not being done this minute. One line each. Done items
are deleted, not ticked: this is not a plan lane, and there is no state
to keep. If an item grows, it leaves this file for plan/ (it needs
phases) or design/deferred.md (it is a parked feature idea).

- README landing-page pass (the same file is the NuGet + GitHub landing page via
  `PackageReadmeFile`): check for faults (found already: "case-senstive" typo in Getting
  Started), and convert the 11-row features table to the style-guide shape - bold-lead
  bullets (`- **Feature**: description`), chunked under subheads since 11 items exceeds
  Miller's 7±2 (`docs/style-guide.md`, "Skills and docs"); the table's long cells
  ("User-defined buses" is a full paragraph) render as a cramped column on nuget.org.
  File the issue when picking it up.
- Fix the hard-rule text in `AGENTS.md` that names the source-generated settings context:
  it lists `PlayerSettingsJson`, which does not exist - the actual context is the internal
  `PlayerAudioSettingsJsonContext` (`src/Duack/PlayerAudioSettings.cs:73`). One-line docs
  fix plus its changelog line; found by the 2026-11-30 api-reviewer audit
  (`docs/plans/vnext/REVIEWS.md`). File the issue when picking it up.

