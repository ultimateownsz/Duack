# Migration notes

Every breaking change since the last shipped preview
(0.1.0-preview.5, 2026-11-01), as old to new pairs. One line per
break; the full story lives in the main `CHANGELOG.md` under the
referenced issue. Each break ships with its matching `duack-skills/`
update, so re-copying the skills after upgrading covers the prose side.

## 0.1.0-preview.6 (unreleased)

- `backend.CurrentTrackElapsedSeconds` / `backend.CurrentTrackDurationSeconds`
  (and the same pair on `MusicManager`)
  -> `manager.Position` / `manager.Duration` (TimeSpan; `TimeSpan.FromSeconds(x)` for
  a float display) - the legacy float readback is removed from `IMusicBackend`, so a
  custom backend implementer deletes the two members instead of implementing them
  (#107)
- any `LoudnessMeter`/`Loudness`/`TrackLoudnessAnalyzer`/`AudioLoudness`/
  `LoudnessComparer` facade call, `LoudnessMeasurement`, or an alias like
  `LoudnessAnalyzer.Analyze`/`MeasureTrack`/`Gain`
  -> the canonical member: `LoudnessAnalyzer.Measure`/`MeasureAll`/`Loudest`/
  `GainToMatch`/`GainDbToMatch`/`NormalizeFile`/`NormalizeDirectory`, and
  `TrackLoudness` for the record (the alias facades and the duplicate record are
  removed, not deprecated) (#106)
- `config.MasterVolume` (on `AudioConfig`, `MusicConfig`, `SfxConfig`)
  -> `config.Buses[BusNames.Master].Volume` (one flat bus table;
  `Music`/`Sfx` likewise) (#36)
- `sfx.Buses["ambience"] = 0.4f` (per-section volume dictionary)
  -> `config.Buses["ambience"].Volume = 0.4f` (`SfxConfig.Buses` is
  now a reference to the shared `BusConfig` table) (#36)
- constructing or deconstructing a `BusView`
  -> add the `DuckRatio` field, then the `StateFactor` field (readback
  carries the live duck ratio and state factor contributions) (#36, #68)
- `MixStateManager` applying a state as a bus-volume write
  -> states are a multiplicative factor layer: authored
  `music 0.4` means "multiply the music bus by 0.4", and a slider
  write mid-transition survives; `ApplyState`/`TransitionTo` no longer
  touch the bus volume (#68)
- a duck source targeting `sfx` ignoring the fixed SFX path
  -> it now scales plain `SfxManager.Play(cue)` equally; re-listen to
  any `sfx`-targeted duck source, existing mixes get audibly quieter
  fixed-path cues while that duck is active (#36)
