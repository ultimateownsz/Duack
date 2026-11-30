# Skills changelog

One line per skill per change, newest first. Each line points at the
main `CHANGELOG.md` entry and the PR that shipped the change; the
details live there, not here. If your copied skill folder is stale,
this file (copied alongside the skills) tells you what changed since
your copy; check [`MIGRATION.md`](MIGRATION.md) for old to new pairs.

## 2026-11-30

- all skills — every SKILL.md gains the `metadata.duack` version stamp and this changelog ships with the directory copy (#83)
- all skills — the version stamp and its intro line now read 0.1.0-preview.6: the last shipped preview is 0.1.0-preview.5 (2026-11-01), and the accumulating release ships as preview.6 (#90)

## 2026-11-28

- mix-states — state targets are a multiplicative factor layer now, not a bus-volume write; `BusView` gains `StateFactor` (#68)
- buses — `BusView` gains the `StateFactor` contribution alongside `DuckRatio` (#68)
- audio-core — readback shapes updated for the state-factor layer (`BusView.StateFactor`) (#68)
- player-settings — slider writes survive an in-flight mix-state transition; both layers compose multiplicatively (#68)

## 2026-11-25

- buses — the flat bus table is the one storage for every volume; one resolver owns the whole table; `BusView` gains `DuckRatio` (#36)
- config — `AudioConfig.MasterVolume` and the per-section `MasterVolume` properties removed; `SfxConfig.Buses` re-typed to the shared `BusConfig` table (#36)
- audio-core — quick reference updated for the flat bus table and the single resolver (#36)
- ducking — a duck source targeting `sfx` now scales the fixed (un-routed) SFX path too (#36)
- sfx-variation — plain `SfxManager.Play` cues now resolve on the `sfx` bus entry; `ZeroEffectiveGain` reports silent fixed-path plays (#36)
- audio-library, crossfade, playlists, concurrency, spatial, adapters, cli, track-duration — unchanged by the bus-table unification; re-copy only for the version stamp (#36)
