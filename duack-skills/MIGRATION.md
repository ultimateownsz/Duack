# Migration notes

Every breaking change since the last shipped preview
(0.1.0-preview.5, 2026-11-01), as before/after pairs. Duack is a
preview: when a design improves, the API changes. This file records
what moved and the new shape so an existing consumer can update; it
is not a compatibility promise. The full story lives in the main
`CHANGELOG.md` under the referenced issue.

## 0.1.0-preview.6 (unreleased)

### Track position/duration readback is TimeSpan (not float seconds) (#107)

**Before (0.1.0-preview.5)**
```csharp
double elapsed  = musicManager.CurrentTrackElapsedSeconds;
double duration = musicManager.CurrentTrackDurationSeconds;

// custom IMusicBackend implementer:
double elapsed  = backend.CurrentTrackElapsedSeconds;
double duration = backend.CurrentTrackDurationSeconds;
```

**After (0.1.0-preview.6)**
```csharp
TimeSpan elapsed  = musicManager.Position;   // TimeSpan.Zero when nothing is audible
TimeSpan duration = musicManager.Duration;   // TimeSpan.Zero when unknown

// float display:
double seconds = musicManager.Position.TotalSeconds;

// custom IMusicBackend implementer: remove the two float members;
// the backend reports position/duration through the TimeSpan surface.
```

### CLI loudness names use the canonical members (#106)

**Before (0.1.0-preview.5)**
```csharp
LoudnessMeasurement m = LoudnessAnalyzer.Analyze(wavPath); // or MeasureTrack(...)
double gain = LoudnessComparer.GainToMatch(track, reference);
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
alias methods like `Analyze`/`MeasureTrack`/`Gain` are removed (not
deprecated). Use the canonical `LoudnessAnalyzer` members above.

### Bus config is one flat table (#36)

**Before (0.1.0-preview.5)**
```csharp
var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)
    .WithMusicMasterVolume(0.8f)
    .WithSfxMasterVolume(0.7f)
    .Build();

config.Music.MasterVolume = 0.8f;
config.Sfx.MasterVolume = 0.7f;
```

**After (0.1.0-preview.6)**
```csharp
var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)        // writes Buses[BusNames.Master].Volume
    .WithMusicMasterVolume(0.8f)   // writes Buses[BusNames.Music].Volume
    .WithSfxMasterVolume(0.7f)     // writes Buses[BusNames.Sfx].Volume
    .Build();

config.Buses[BusNames.Master].Volume = 0.9f;
config.Buses[BusNames.Music].Volume = 0.8f;
config.Buses[BusNames.Sfx].Volume = 0.7f;
```

### SFX/user bus volumes live in the shared bus table (#36)

**Before (0.1.0-preview.5)**
```csharp
sfx.Buses["ambience"] = 0.4f; // per-section volume dictionary
```

**After (0.1.0-preview.6)**
```csharp
config.Buses["ambience"].Volume = 0.4f; // BusConfig in the shared table
// SfxConfig.Buses is a reference to that shared BusConfig table.
```

### `BusView` now carries duck and state-factor readback (#36, #68)

**Before (0.1.0-preview.5)**
```csharp
// BusView exposed volume/mute/pause/effective gain (no duck/state factor).
foreach (var v in mixer.Views)
    Console.WriteLine($"{v.Name} vol={v.Volume} eff={v.EffectiveGain}");
```

**After (0.1.0-preview.6)**
```csharp
foreach (BusView v in mixer.Views)
    Console.WriteLine(
        $"{v.Name} vol={v.Volume} eff={v.EffectiveGain} duck={v.DuckRatio} state={v.StateFactor}");

// record shape (positional):
// BusView(string Name, float Volume, bool Muted, bool Paused,
//         float EffectiveGain, float DuckRatio, float StateFactor = 1f)
```

Code that constructs/deconstructs `BusView` positionally must add
`DuckRatio`, then `StateFactor`.

### Mix states are a multiplicative factor layer (#68)

**Before (0.1.0-preview.5)**
```csharp
// Applying a state wrote the bus volume.
mixStates.ApplyState("combat"); // overwrote bus volumes to the state's targets
```

**After (0.1.0-preview.6)**
```csharp
// A state multiplies the authored bus volume; sliders and transitions compose.
mixStates.ApplyState("combat");          // factor layer (instant)
mixStates.TransitionTo("calm", 2f);       // eased; Update(dt) each frame

// effective = master * busVolume * stateFactor * (muted/paused ? 0 : 1) * duck * fade
// A bus-volume/slider write mid-transition survives because it is a separate layer.
```

### A duck source targeting `sfx` now scales the fixed SFX path too (#36)

**Before (0.1.0-preview.5)**
```csharp
.WithDuckSource("sfx-duck", new DuckSourceConfig { Target = BusNames.Sfx, ... })
// Ducking affected routed/bus-resolved SFX, but plain Play("hit") could bypass it.
```

**After (0.1.0-preview.6)**
```csharp
.WithDuckSource("sfx-duck", new DuckSourceConfig { Target = BusNames.Sfx, ... })
// The same duck now scales plain sfx.Play("hit") as well (one semantic, one path).
// Re-listen: fixed-path cues get quieter while that duck is active.
```
