[![Discord](https://img.shields.io/discord/586997072373481494?logo=discord&style=social)](https://discord.gg/M2TvCx9zXa)
[![Keep Android Open](https://img.shields.io/badge/Keep_Android_Open-keepandroidopen.org-3DDC84?logo=android&logoColor=white)](https://keepandroidopen.org)

# Duack

Not duck, not quack. Duack.

An audio library that supports crossfades, ducking and playlists for MonoGame, KNI, and FlatRedBall games — configured in code.

The whole mix is code. This is the authoring surface:

```csharp
using Duack;

var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)
    .WithCrossfadeSeconds(1.5f)
    .WithDuckSource("sfx", new DuckSourceConfig { Ratio = 0.25f })
    .Build();

// Buses, contexts, duck sources, voice limits, hot reload: duack-skills/config/SKILL.md
```

---

[![NuGet](https://img.shields.io/nuget/vpre/Duack?style=social&logo=nuget&label=Duack)](https://www.nuget.org/packages/Duack)

[![NuGet](https://img.shields.io/nuget/vpre/Duack.MonoGame?style=social&logo=nuget&label=Duack.MonoGame)](https://www.nuget.org/packages/Duack.MonoGame)

[![NuGet](https://img.shields.io/nuget/vpre/Duack.KNI?style=social&logo=nuget&label=Duack.KNI)](https://www.nuget.org/packages/Duack.KNI)

> [!IMPORTANT]
> Duack ships as a **preview** release: the API may change between versions.

## What is Duack

Duack is a simple audio library for MonoGame, KNI and FlatRedBall games, on desktop and in the browser. It handles smooth music transitions and volume control, plus the rest of the audio work you would otherwise hand-roll.

### Samples

Each sample is a complete runnable demo built on the library — open the source to see real usage patterns.

|                                                                                | Sample | Play |
|--------------------------------------------------------------------------------|--------|------|
| <img src="docs/screenshots/crossfade.png" alt="Crossfade sample" width="1022"> | **[Crossfade](samples/Duack.Sample.Crossfade)**<br>An interactive front-end for the crossfade API — watch playlists sequence live, A/B crossfade durations (4s/8s/12s/16s), toggle crossfade on/off to hear hard cut vs equal-power ramp, and drag a master volume slider against a live meter. Full keyboard, mouse and gamepad control, with an on-screen control legend. Identical crossfade behavior across Chromium and Firefox. | [▶ Open the live demo](https://ultimateownsz.github.io/Duack/) |

> [!IMPORTANT]
> The web demos need one gesture before sound plays — browsers suspend audio until a
> real user interaction: a click, a keypress, or a gamepad button. In Firefox a gamepad
> press alone unlocks audio; in Chromium a run started from the pad also needs one click
> or keypress (the on-screen hint stays until then).

If the built-in path were enough, you would not be reading this. Duack is for the cases where you need:

| Features                   | Description                                                                                                                                                                                                    |
|----------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Crossfading                | Overlap two songs on desktop; on web, sequence fade-out → swap → fade-in. Also support standalone fade-in and fade-out.                                                                                        |
| Runtime playlist control   | Provide a `MusicPlaylistController` with `Play`, `Next`, and `Stop`, repeat modes, and bag-style shuffle so tracks don’t repeat until the bag empties.                                                         |
| Centralized volume chain   | Compose volume deterministically from Master → music/SFX buses, per-context scales, and player settings. User buses (ambience, UI...) add one more named factor, routed per cue.                              |
| User-defined buses         | Name buses in code (`AudioConfigBuilder.WithBus`) alongside the pre-registered master/music/sfx entries of one flat table (`AudioConfig.Buses`), route cues with a per-play `bus` argument, and control each at runtime with volume, mute, pause, a global master mute, and ref-counted duck holds, with a unified per-bus readback (`Views`). Buses are volume arithmetic — no mixer graph.  |
| Music [ducking](https://en.wikipedia.org/wiki/Ducking)              | Duck music under sound effects. Declare duck sources with ratio, attack, hold, and release; trigger them by cue, meter live gain, and support hot updates with `ReloadDuckSources()` if available.             |
| Cue variation              | Offer [XACT](https://en.wikipedia.org/wiki/Cross-platform_Audio_Creation_Tool)-style via the `MarbleBag` class for variant selection and authored per-play jitter: pitch for music, and pitch plus volume for SFX. |
| Voice limiting            | Bound simultaneous SFX with `WithVoiceLimit` / `WithCueVoiceLimit` — global and per-cue caps, `VoiceStealingPolicy` (oldest, quietest, priority) stealing, `PlayDetailed` refusal reasons, and an `ActiveVoiceCount` readback. |
| 2D positional SFX         | Place one-shots in the world with `PlayAt` and `SetListener`: saturating pan, distance models with an exact mute floor, and `SfxSpatialVoice` re-mix for moving sources — on both heads over `ISfxPositionalBackend`. |
| Named mix states          | Author per-bus target vectors with `WithMixState`; `MixStateManager.ApplyState` applies a state instantly and `TransitionTo` eases to it over a duration. States are a factor layer over authored bus volumes, so they compose with player settings instead of overwriting them. |
| Track duration and position | Read `MusicManager.Position` and `MusicManager.Duration` for a now-playing timer; the duration comes from your clip library, since the core does not probe audio files. |
| Persistent player settings | Support file, `localStorage`, and in-memory stores; sanitize settings and layer them over the authored mix.                                                                                                    |
| Shared desktop and web mix | Use one core over `IMusicBackend` and `ISfxBackend`; MonoGame and KNI adapters share configuration, playlists, and ducking.                                                                                    |
| Code-first authoring       | Provide an `AudioConfigBuilder`; use the `SFX/` and `Tracks/` directory convention to avoid cue registration.                                                                                                  |
| Self-sequencing playlists  | Let playlists sequence and shuffle tracks while preventing the same track from playing twice in a row.                                                                                                         |
| Lightweight dependencies   | Keep the core pure BCL, with heavyweight codec tooling outside the game.                                                                                                                                       |

**What it's not**: middleware.
- No editor, no mixer graph, no content pipeline beyond your audio files. Buses are volume arithmetic on one chain and effects (when they land) are baked at build time. The engine APIs play sounds; Duack owns the mix.
Duack replaces the ad-hoc audio code indie teams write themselves when middleware is too heavy.
- No UI tooling. For game UI, check out [Gum UI](https://github.com/vchelaru/Gum). Duack stays code-only, but transition state (crossfade progress, duck meter) is already queryable, and more can be exposed on request.

### Build tooling (optional, web/KNI)

For web builds, install the `duackcli` .NET tool to scan your audio directory into `audio-manifest.json`
and convert WAV masters to OGG:

```bash
dotnet tool install --global DuackCli
duackcli scan <audioRoot>
```

Install the DuackCli version matching your Duack package preview; the CLI
tags (`cli-v*`) release in lockstep with library previews.

## Version history

One line per released preview; the full detail lives in [CHANGELOG.md](CHANGELOG.md).

- **0.1.0-preview.7** - gamepad-playable crossfade sample; audio-unlock hints on the web
  samples and the deployed Pages site.
- **0.1.0-preview.6** - named mix-state story demos on both heads; `PlayDetailed` result
  detail; per-track repeat loops; 3.5 s default crossfade; player-settings overlays
  preserving the authored config.
- **0.1.0-preview.5** - Blazor control overlay for the crossfade sample (the legacy canvas
  UI removed); web player-settings persistence; live transition meter.
- **0.1.0-preview.4** - clip-based music/SFX backends in the core; the code-first config
  surface (`audio-config.json` compatibility removed); the release process documented.

## Documentation
Each topic is one self-contained Markdown guide in duack-skills/. Read them yourself, or copy the folder into .claude/skills/ so your AI coding assistant works with Duack's real API instead of guessing.

## Getting started

You need the [.NET 10 SDK.](https://dotnet.microsoft.com/download)

The packages multi-target `net8.0` and `net10.0`, so games still on .NET 8 (e.g. FlatRedBall 1 — `Duack.MonoGame` on desktop, `Duack.KNI` for web builds) can reference them without retargeting. FlatRedBall 2 is supported on the current target.

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (Duack.KNI for browser/WASM)
```

Put your audio files in two folders; that's the whole setup. No cue registration, no content pipeline step (case-sensitive: `SFX`/`Tracks`, lowercase extensions):
```
Content/Audio/
  SFX/       # one-shots (wav preferred)
  Tracks/    # loops and songs (ogg preferred)
```

With the mix built in code (the `AudioConfigBuilder` example at the top of this page — the full config surface: duack-skills/config/SKILL.md), wire it in your library/engine (desktop, MonoGame):
```csharp
using Duack;
using Duack.MonoGame;

var library   = AudioLibrary.ScanDirectory(audioRoot);   // SFX/ + Tracks/ convention, no cue registration
var playlists = library.BuildPlaylists();    // one looping playlist per track, plus a bag-shuffled "music" playlist
var clips     = new SoundEffectClipLibrary(library);

var music = new MusicManager(
    new SoundEffectMusicBackend(clips),
    new MusicPlaylistController(playlists),
    config.Music, masterVolume: config.Buses[BusNames.Master].Volume);

var sfx = new SfxManager(library,
    new SoundEffectSfxBackend(clips), music,
    masterVolume: config.Buses[BusNames.Master].Volume,
    sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
    sfxConfig: config.Sfx);

music.Play("overworld");          // playlist lookup: BuildPlaylists() named this single-track playlist after the track
sfx.Play("notice", duck: true);   // pulses the "sfx" duck source: the music dips and recovers automatically

// once per frame:
music.Update(dt);
```

Playlists for automatic sequencing (a battle sequence of intro -> loop -> victory, for example; `Repeat` applies to the whole playlist, while a track's own `repeat:` flag holds just that track — the intro plays once, then `battle-loop` loops forever):
```csharp
using Duack;

var playlists = new PlaylistConfigBuilder()
    .WithPlaylist("battle-sequence", p => p
        .Track("battle-intro", "Battle")
        .Track("battle-loop",  "Battle", repeat: true)
        .Track("victory",      "Battle")
        // Repeat/shuffle semantics and per-mode behavior: duack-skills/playlists/SKILL.md
        .Repeat(PlaylistRepeatMode.Off))
    .Build();
```

The same on the web (KNI / WASM); the browser can't list your files, so generate a manifest once and check it in:
```sh
dotnet tool install --global DuackCli
duackcli scan Content/Audio        # writes audio-manifest.json
```

```csharp
using Duack;
using Duack.KNI;
var manifest  = AudioLibraryManifestJson.Deserialize(manifestJson);
var library   = AudioLibrary.FromManifest(manifest);
var playlists = library.BuildPlaylists();    // same auto playlists as desktop

var music = new MusicManager(
    // contentRoot must point at Tracks/ — the backend default predates the two-directory convention and 404s under the standard layout
    new MediaPlayerMusicBackend(new KniMediaPlayerHost(), contentRoot: "Content/Audio/Tracks"),
    new MusicPlaylistController(playlists), config.Music, masterVolume: config.Buses[BusNames.Master].Volume);

// One-shot cues: WebAudio, URLs relative to the app root
var sfxUrls = library.Sfx.Select(cue => new KeyValuePair<string, string>(cue, $"Content/Audio/SFX/{cue}.wav"));
var sfx = new SfxManager(library, new WebAudioSfxBackend(new WebAudioNative(), sfxUrls), music,
    masterVolume: config.Buses[BusNames.Master].Volume,
    sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
    sfxConfig: config.Sfx);
music.Update(dt);                 // same update code as desktop
```

## Need help?

- **Discord** (fastest): https://discord.gg/M2TvCx9zXa
- **Issues**: https://github.com/ultimateownsz/Duack/issues

#### Optional: the duackcli helper

> [!TIP]
> **Desktop-only tooling, not a runtime dependency.**
> The CLI runs on your dev machine at build
> time (encoding, scanning, normalizing). It never ships to the browser and is not required at
> runtime — the web head only reads the checked-in `audio-manifest.json` it produced.

Nothing in Duack requires the CLI. The library is fully usable from code alone. It exists for the moments automation is faster than typing:

- **Files that won't load are reported, not swallowed.** `duackcli scan` warns (exit 0) about
  files the loader can never open — wrong type or an upper-cased extension — and the runtime
  loaders emit a `[Audio] Could not load ...` debug trace per failed cue (visible in Debug
  builds) instead of failing silently. Silent audio failures are the XNA pain Duack refuses to repeat.

- **Web builds without ceremony.** `convert` produces the OGG files a KNI/WASM project needs; SFX stay WAV unless asked, and a track-tagged WAV converts without a playlist entry naming it. `scan` writes the AOT-safe audio manifest the web head loads instead of directory scanning.
- **Classification pinned in the file, not the filename.** `tag`/`untag` write or remove the `DUCK` role tag (`track` or `sfx`) in a WAV's or OGG's own metadata; the next `scan` honors it wherever the file sits, and `convert` carries it into the OGG output.
- **Loudness you can measure.** `normalize` measures track loudness and writes gain-adjusted WAVs.
- **Docs that ship with the binary.** `skill` prints the agent-facing CLI guide for the installed tool version, so an AI assistant that finds `duackcli` gets matching docs without the repo.

| Command | Syntax | What it does |
|---------|--------|---------------|
| `convert` | `duackcli convert <contentDir> <outDir> [--playlists <file> \| --all]` | Encodes WAV songs to OGG for web builds (SFX stay WAV; a track-tagged WAV is a song too) and copies already-encoded OGGs through. |
| `scan` | `duackcli scan <audioRoot> [--out <file>]` | Writes the `audio-manifest.json` the web head loads, classifying each cue by DUCK role tag first, directory second; warns about unloadable files and minute-long audio in `SFX/`. |
| `normalize` | `duackcli normalize <dir> [<outDir>] [--out <dir>]` | Measures track loudness and writes gain-adjusted WAVs matching the loudest track. |
| `tag` | `duackcli tag <file> <track \| sfx>` | Writes the DUCK role tag into a WAV's or OGG's own metadata, so the file classifies by its contents wherever it sits. |
| `untag` | `duackcli untag <file>` | Removes the DUCK role tag (a no-op success on an untagged file). |
| `skill` | `duackcli skill` | Prints the agent-facing CLI guide for the installed tool version. |

Install the published tool and run it from anywhere:

```sh
dotnet tool install --global DuackCli
duackcli <command>
```

Working inside a clone of this repository, you can also run it in place:

```sh
dotnet run --project tools/DuackCli -- <command>
```
