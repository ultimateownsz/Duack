---
name: config
description: Duack configuration — AudioConfig/AudioConfigBuilder, Sanitize clamping, source-generated contexts, host-driven hot reload (no built-in file watcher). Use when authoring config in code, configuring buses/contexts/duck sources, or setting player settings.
metadata:
  duack: 0.1.0-preview.6
  packages:
    - Duack
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.6). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Configuration

**Where this works**: Desktop and browser/WASM - authoring and sanitizing config is pure core; add an adapter when you also want playback.

Install the package this feature needs:

```sh
dotnet add package Duack --prerelease
```

## Code-First Configuration

Duack is **code-first**: author the mix in C# via `AudioConfigBuilder`.

```csharp
var config = new AudioConfigBuilder()
    .WithMasterVolume(1f)
    .WithMusicMasterVolume(0.9f)
    .WithSfxMasterVolume(0.7f)
    .WithCrossfadeSeconds(1.5f)
    .WithContext("battle", 0.8f)
    .WithDuckSource("sfx", new DuckSourceConfig { Ratio=0.25f, AttackSeconds=0.06f, ReleaseSeconds=0.35f })
    .WithMusicCueVariation(new CueVariation(0.1f, 0.05f))
    .WithSfxCueVariation(new CueVariation(0.15f, 0.1f))
    .Build();
```

## Schema & versioning

- `AudioConfig` is code-first and has no document serialization or schema stamp.
- Player preferences are the schema-versioned payload here: `PlayerAudioSettings.CurrentSchemaVersion = 1`,
  with its own `SchemaVersion` field normalized by `Sanitize()`. See `player-settings`.

## Sanitize() clamping

- Every bus's `Volume` in `AudioConfig.Buses` (the one flat table: master/music/sfx plus user
  buses) → [0,1].
- Music.CrossfadeSeconds → [0.1, 10].
- Contexts → [0,1].
- Duck sources: Ratio [0,1], Attack/Hold/Release >= 0; `Target` names what the source ducks ("music" default, or a user bus).
- CueVariation rebuilt (ranges normalized).
- Voice limits and spatial settings sanitized in place.

`PlayerAudioSettings.Sanitize()` same bounds, NaN → low bound.

## User-defined buses

Named buses sit below master alongside the fixed music/SFX pair — one more multiplication, no
mixer graph. Routing: the bus is a per-play argument; contexts stay music-only.

```csharp
var config = new AudioConfigBuilder()
    .WithBus("ambience", 0.4f)
    .WithBus("ui", 0.9f)
    .Build();

var sfx = new SfxManager(library, backend, music, sfxConfig: config.Sfx);
sfx.Play("birds", bus: "ambience");       // routes; unknown names fall back to SFX + BusFellBack event
sfx.Buses.SetMute("ambience", true);      // hot, zero gain, raises Changed
```

Full setup, runtime control (mute/pause/master mute), bus ducking, ref-counted holds, and the
no-silent-failure reports live in [../buses/SKILL.md](../buses/SKILL.md).

## JSON contexts

- Source-generated contexts (no reflection; WASM/trimming safe): `PlaylistConfigJsonContext`,
  `PlayerAudioSettingsJsonContext`, `AudioLibraryManifestJsonContext` (all in the core).

## Hot reload (host integration)

Duack provides the pieces to support hot reload if your host wants it: apply player overrides with
`PlayerSettings.ApplyOverrides(authored)`, and tell the music manager to refresh duck
sources with `MusicManager.ReloadDuckSources()` (duck state is preserved; existing sources
swap params in place). Duack has **no built-in file watching** — file monitoring is the
host's responsibility (and varies by engine; not standard in MonoGame/KNI).

See also: `buses` (the full bus surface), `concurrency` (voice limits), `cli`, `player-settings`, `audio-core`.
