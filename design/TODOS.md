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


- Decide the fate of the CLI loudness alias wall (`tools/DuackCli/LoudnessAliases.cs`):
  five facades x ~22 methods, 110 public members that 1:1 delegate to `LoudnessAnalyzer`
  (which carries its own ~13 in-type aliases, `LoudnessAnalyzer.cs:189`), so one
  operation has up to seven public names. Deliberate AI-discoverability surface
  (f60f2f2), but it is 65% of the CLI's public lines, multiplies the preview-breaking
  surface, and now rides the IntelliSense set (D31). Either keep it with a stated
  reason in the code comment, or deprecate the facades behind `[Obsolete]` in a later
  preview (a preview break needing its own changelog entry). Found by the 2026-11-30
  api-reviewer surface audit (`docs/plans/vnext/REVIEWS.md`). Filed as #106 — picked
  up as a follow-up PR after #105 lands.

- Decide the legacy float readback's deprecation (`IMusicBackend.CurrentTrackElapsedSeconds`/
  `CurrentTrackDurationSeconds`, `src/Duack/IMusicBackend.cs:72`): the `TimeSpan`
  surface (`Position`/`Duration`) is the taught one, but the floats are interface
  members every backend implementer (and every test fake) must provide, so removal is a
  real interface break for a later preview — deprecate with `[Obsolete]` first or
  leave until the API stabilizes past preview. Also from the 2026-11-30 api-reviewer
  surface audit. File the issue when picking it up.
