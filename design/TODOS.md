# Small one-offs

Items too small for a plan initiative (a doc fix, a sample tweak, a
rename) that are not being done this minute. One line each. Done items
are deleted, not ticked: this is not a plan lane, and there is no state
to keep. If an item grows, it leaves this file for plan/ (it needs
phases) or design/deferred.md (it is a parked feature idea).

- Fix the hard-rule text in `AGENTS.md` that names the source-generated settings context:
  it lists `PlayerSettingsJson`, which does not exist - the actual context is the internal
  `PlayerAudioSettingsJsonContext` (`src/Duack/PlayerAudioSettings.cs:73`). One-line docs
  fix plus its changelog line; found by the 2026-11-30 api-reviewer audit
  (`docs/plans/vnext/REVIEWS.md`). File the issue when picking it up.

