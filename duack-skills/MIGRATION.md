# Migration notes

Before/after examples for API changes in the 0.1.0-preview.6 and later lines. Duack
is a preview: when a design improves, the API changes. This file records the moved
shapes so an existing consumer can update; it is not a compatibility promise.
The full story lives in the main `CHANGELOG.md` under the referenced issue.

## Unreleased

### Renames (sample projects; update any path references)

- **The web bridges are `duack-music.js` / `duack-webaudio.js` on every head;
  `webaudio-sfx.js` and the flat `window.DuackWebAudio` global are retired.** (#297)
  KNI-based heads that served `webaudio-sfx.js` now serve the shared `duack-webaudio.js`
  (same file, same capability code) and KNI-based sample heads' music rides the
  `duack-music.js` bridge through `Duack.KNI`'s `AudioElementMediaPlayerHost`.
  Migrate page script tags and any host JS that touched the old global:
  `window.DuackWebAudio.<member>` → `window.DuackAudio.sfx.<member>` (members unchanged);
  `KniMediaPlayerHost` stays for hosts that want the nkast stack.

- **`.Web` now means MonoGame.Web; KNI web heads are `.KNI`.** (#297) The crossfade
  sample's KNI/Blazor head `samples/Crossfade/Duack.Sample.Crossfade.Web` is renamed
  `samples/Crossfade/Duack.Sample.Crossfade.KNI` (assembly `Duack.Sample.Crossfade.KNI`),
  and the MonoGame.Web head is `samples/Crossfade/Duack.Sample.Crossfade.Web`
  (`Duack.MonoGame.Web` adapter). CI/pages paths and the skills' sample mentions follow;
  the Story head's same-shape rename ships with its own changeover.

### Behavior/format changes (no API-shape migration)

- **`audio-manifest.json` gains per-cue `entries`; schema_version is 2.** (#203) Each cue's
  resolved `role` (`sfx`/`track`), what decided it (`classified_by`: `tag`/`directory`), and the
  file's physical `path` ride the entries map; a tag-classified cue is probed at its physical
  path first. Version 1 manifests keep loading unchanged - re-run `duackcli scan` to pick up
  role entries, or do nothing at all: both stay valid.

### New (not a break)

- **The DUCK role tag** (#203, #206): a file can declare its role in its own metadata
  (WAV `LIST/INFO` `DUCK`, OGG Vorbis comment `DUCK`), classified tag-first with the directory
  convention as fallback. The spec is the audio-library skill's `references/role-tag-spec.md`; the constants ship as
  `Duack.AudioRoleTag` so no consumer types the strings.

## 0.1.0-preview.6

### Track position/duration readback is TimeSpan (not float seconds) (#107)

**Before (0.1.0-preview.5)**
```csharp
float elapsed = musicManager.CurrentTrackElapsedSeconds;
float? duration = musicManager.CurrentTrackDurationSeconds;

// custom IMusicBackend implementer (preview.5 surface):
float CurrentTrackElapsedSeconds { get; }
float? CurrentTrackDurationSeconds { get; }
```

**After (0.1.0-preview.6)**
```csharp
TimeSpan elapsed = musicManager.Position;   // TimeSpan.Zero when nothing is audible
TimeSpan duration = musicManager.Duration;  // TimeSpan.Zero when unknown

// float display:
double seconds = musicManager.Position.TotalSeconds;

// custom IMusicBackend implementer: remove CurrentTrackElapsedSeconds/CurrentTrackDurationSeconds
// and implement the current IMusicBackend members (Pause/Resume, Position/Duration as TimeSpan,
// Seek, SupportsSeek, IsPaused) - see src/Duack/IMusicBackend.cs.
```

### Bus config is one flat table (#36)

**Before (0.1.0-preview.5)**
```csharp
var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)
    .WithMusicMasterVolume(0.8f)
    .WithSfxMasterVolume(0.7f)
    .Build();

config.MasterVolume = 0.9f;
config.Music.MasterVolume = 0.8f;
config.Sfx.MasterVolume = 0.7f;

var music = new MusicManager(backend, playlists, config.Music,
    masterVolume: config.MasterVolume * config.Music.MasterVolume);
var sfx = new SfxManager(library, sfxBackend, music,
    masterVolume: config.MasterVolume,
    sfxBusVolume: config.Sfx.MasterVolume);
```

**After (0.1.0-preview.6)**
```csharp
var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)        // writes Buses[BusNames.Master].Volume
    .WithMusicMasterVolume(0.8f)   // writes Buses[BusNames.Music].Volume
    .WithSfxMasterVolume(0.7f)     // writes Buses[BusNames.Sfx].Volume
    .WithBus("ambience", 0.55f)    // user bus (new in preview.6)
    .Build();

config.Buses[BusNames.Master].Volume = 0.9f;
config.Buses[BusNames.Music].Volume = 0.8f;
config.Buses[BusNames.Sfx].Volume = 0.7f;

var music = new MusicManager(backend, playlists, config.Music,
    masterVolume: config.Buses[BusNames.Master].Volume);
var sfx = new SfxManager(library, sfxBackend, music,
    masterVolume: config.Buses[BusNames.Master].Volume,
    sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
    sfxConfig: config.Sfx); // wires the bus table (incl. user buses) + SFX settings

sfx.Play("birds", bus: "ambience");
```

### CLI loudness names use the canonical members (#106)

**Before (0.1.0-preview.5)**
```csharp
// Older alias/facade names (removed): e.g. LoudnessAnalyzer.Analyze/MeasureTrack,
// LoudnessMeasurement, LoudnessComparer/LoudnessMeter/Loudness/... facades.
```

**After (0.1.0-preview.6)**
```csharp
TrackLoudness track = LoudnessAnalyzer.Measure(wavPath);
IReadOnlyList<TrackLoudness> all = LoudnessAnalyzer.MeasureAll(wavPaths);
TrackLoudness? loudest = LoudnessAnalyzer.Loudest(all);
double gain = LoudnessAnalyzer.GainToMatch(track, reference);
double gainDb = LoudnessAnalyzer.GainDbToMatch(track, reference);
LoudnessAnalyzer.NormalizeFile(inputPath, outputPath, gain);
```

The alias facades (`LoudnessMeter`/`Loudness`/`TrackLoudnessAnalyzer`/
`AudioLoudness`/`LoudnessComparer`), the `LoudnessMeasurement` record, and
alias methods like `Analyze`/`MeasureTrack`/`Gain` are removed. Use the
canonical `LoudnessAnalyzer` members above.

### New in 0.1.0-preview.6 (not a 0.1.0-preview.5 break)

Selected surfaces that are new in preview.6 (no 0.1.0-preview.5 shape to migrate).
The shapes below show the current API.

### Bus runtime/readback (`BusMixer` / `BusView`) (#36, #68)

```csharp
BusMixer buses = sfx.Buses; // or musicManager.Buses
buses.SetBus("ambience", 0.7f);
buses.SetMute("ambience", true);
buses.SetPaused("ambience", false);
buses.MasterMuted = false;

foreach (BusView v in buses.Views)
    Console.WriteLine($"{v.Name} vol={v.Volume} eff={v.EffectiveGain} duck={v.DuckRatio} state={v.StateFactor}");

// BusView(string Name, float Volume, bool Muted, bool Paused,
//         float EffectiveGain, float DuckRatio, float StateFactor = 1f)
```

### Mix states are a multiplicative factor layer (#68)

```csharp
var states = new MixStateManager(config.MixStates, musicManager.Buses, sfx.Buses);
states.ApplyState("combat");          // instant
states.TransitionTo("calm", 2f);      // eased; call states.Update(dt) each frame

// Bus volume, state factor, mute/pause, and duck compose (duck is reported separately as DuckRatio).
// A slider/bus-volume write survives a transition because it is a separate layer.
```

### Bus-targeted duck source (#36)

```csharp
var config = new AudioConfigBuilder()
    .WithDuckSource("sfx-duck", new DuckSourceConfig { Target = BusNames.Sfx, Ratio = 0.35f })
    .Build();
// Scales SFX routed to that bus (including the fixed SFX path) while the duck is active.
```

### Spatial SFX and voice concurrency (#34, #38)

```csharp
var config = new AudioConfigBuilder()
    .WithSpatial(new SpatialConfig { MaxDistance = 32f, PanDistance = 12f })
    .WithVoiceLimit(globalMaxVoices: 16, defaultVoiceSeconds: 0.5f)
    .WithCueVoiceLimit("footstep", new CueVoiceLimit { MaxVoices = 4 })
    .Build();

var sfx = new SfxManager(library, sfxBackend, music,
    masterVolume: config.Buses[BusNames.Master].Volume,
    sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
    sfxConfig: config.Sfx);

sfx.SetListener(playerX, playerY);
SfxSpatialVoice? voice = sfx.PlayAt("footstep", sourceX, sourceY, bus: "sfx"); // null if refused/muted/no positional backend
voice?.SetPosition(sourceX + 4f, sourceY); // re-mixes the live voice
voice?.Stop();
var result = sfx.PlayDetailed("footstep", priority: 10); // Played | MutedZeroGain | UnknownCue | RejectedBelowPriority | BackendRefused
sfx.Update(deltaSeconds); // ages limiter voices / prunes finished positional records
```

### Behavior/default changes (no 0.1.0-preview.5 API-shape migration)

- `PlayerSettings.ApplyOverrides` now preserves the authored graph (user buses,
  contexts, duck sources, cue variation, voice limits, spatial settings, mix
  states) and overlays only the player-tunable values (master/music/SFX +
  crossfade). A failed `PlayerSettings.SaveOverrides` write reports through
  `PlayerSettings.Diagnostics` (defaults to `ConsolePlayerSettingsDiagnostics`);
  load failures fall back to the authored values. (#150, #46)
- The default crossfade is 3.5 s (was 1.2 s) in both `MusicConfig` and
  `PlayerAudioSettings`. Existing saved settings keep their stored value. (#141)
