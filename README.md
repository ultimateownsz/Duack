[![Discord](https://img.shields.io/discord/586997072373481494?logo=discord&style=social)](https://discord.gg/M2TvCx9zXa)
[![Keep Android Open](https://img.shields.io/badge/Keep_Android_Open-keepandroidopen.org-3DDC84?logo=android&logoColor=white)](https://keepandroidopen.org)

# Duack

Not duck, not quack. Duack.

An audio library that supports crossfades, ducking and playlists for MonoGame, KNI, and FlatRedBall games — configured in code.

[![NuGet](https://img.shields.io/nuget/vpre/Duack?style=social&logo=nuget&label=Duack)](https://www.nuget.org/packages/Duack)

[![NuGet](https://img.shields.io/nuget/vpre/Duack.MonoGame?style=social&logo=nuget&label=Duack.MonoGame)](https://www.nuget.org/packages/Duack.MonoGame)

[![NuGet](https://img.shields.io/nuget/vpre/Duack.KNI?style=social&logo=nuget&label=Duack.KNI)](https://www.nuget.org/packages/Duack.KNI)

[![NuGet](https://img.shields.io/nuget/vpre/Duack.MonoGame.Web?style=social&logo=nuget&label=Duack.MonoGame.Web)](https://www.nuget.org/packages/Duack.MonoGame.Web)

[![NuGet](https://img.shields.io/nuget/vpre/DuackCli?style=social&logo=nuget&label=DuackCli)](https://www.nuget.org/packages/DuackCli)

> [!IMPORTANT]
> Duack ships as a **preview** release: the API may change between versions.

## What is Duack

Duack is a simple audio library for MonoGame, KNI and FlatRedBall games, on desktop and in the browser. It handles smooth music transitions and volume control, plus the rest of the audio work you would otherwise hand-roll. It is not middleware: no editor, no mixer graph, no content pipeline beyond your audio files. The engine APIs play sounds; Duack owns the mix.

### Samples

Each sample is a complete runnable demo built on the library — open the source to see real usage patterns.

|                                                                                | Sample                                                                                                                                      | Play                                                       |
|--------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------|
| <img src="docs/screenshots/crossfade.png" alt="Crossfade sample" width="1022"> | **[Crossfade on MonoGame.Web](samples/Crossfade/Duack.Sample.Crossfade.Web)** <br>Identical crossfade behavior across Chromium and Firefox. | [▶ Try in browser](https://ultimateownsz.github.io/Duack/) |

> [!IMPORTANT]
> The web demos need one gesture before sound plays — browsers suspend audio until a
> real user interaction: a click, a keypress, or a gamepad button. In Firefox a gamepad
> press alone unlocks audio; in Chromium a run started from the pad also needs one click
> or keypress (the on-screen hint stays until then).

### Features

- Crossfading — overlap two songs on desktop; on web, fade-out → swap → fade-in. Standalone fade-in and fade-out too.
- Playlists — runtime `Play`/`Next`/`Stop`, repeat modes, bag-style shuffle, self-sequencing without back-to-back repeats.
- Centralized volume chain — Master → music/SFX buses, per-context scales, and player settings, composed deterministically.
- User-defined buses — name buses in code, route cues per play, control volume/mute/pause at runtime; volume arithmetic, not a mixer graph.
- Music [ducking](https://en.wikipedia.org/wiki/Ducking) — duck music under sound effects: ratio, attack, hold, release, live gain metering, hot updates.
- Cue variation — [XACT](https://en.wikipedia.org/wiki/Cross-platform_Audio_Creation_Tool)-style variant selection (`MarbleBag`) plus per-play pitch and volume jitter.
- Voice limiting — global and per-cue caps with oldest/quietest/priority stealing and refusal reasons.
- 2D positional SFX — `PlayAt` and `SetListener`: pan, distance models, moving-source re-mix.
- Named mix states — per-bus target vectors, applied instantly or eased over a duration; a layer over the authored mix, so they compose with player settings.
- Track duration and position — a now-playing timer; durations come from your clip library.
- Persistent player settings — file, `localStorage`, or in-memory stores, layered over the authored mix.
- Code-first authoring — `AudioConfigBuilder` plus the `SFX/` and `Tracks/` directory convention; no cue registration.

Each of these has a self-contained guide in [`duack-skills/`](duack-skills/README.md) — the single source of truth, kept current with each preview.

**What it's not**: middleware.
- No editor, no mixer graph, no content pipeline beyond your audio files. Buses are volume arithmetic on one chain and effects (when they land) are baked at build time. The engine APIs play sounds; Duack owns the mix.
Duack replaces the ad-hoc audio code indie teams write themselves when middleware is too heavy.
- No UI tooling. For game UI, check out [Gum UI](https://github.com/vchelaru/Gum) — the [crossfade desktop sample](samples/Crossfade/Duack.Sample.Crossfade.Desktop) showcases the two together: its controls, legend, and transition meter are Gum Forms over Duack's queryable state. Duack stays code-only, but transition state (crossfade progress, duck meter) is already queryable, and more can be exposed on request.

## Getting started

You need the [.NET 10 SDK.](https://dotnet.microsoft.com/download)

The packages multi-target `net8.0` and `net10.0`, so games still on .NET 8 (e.g. FlatRedBall 1 — `Duack.MonoGame` on desktop, a web adapter for browser/WASM builds) can reference them without retargeting. FlatRedBall 2 is supported on the current target.

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (Duack.MonoGame.Web for the browser; Duack.KNI for a KNI/Blazor head)
```

Put your audio files in two folders; that's the whole setup. No cue registration, no content pipeline step (case-sensitive: `SFX`/`Tracks`, lowercase extensions):
```
Content/Audio/
  SFX/       # one-shots (wav preferred)
  Tracks/    # loops and songs (ogg preferred)
```

Author the mix in code — buses, duck sources, crossfade length, voice limits, everything lives on the builder:

```csharp
using Duack;

var config = new AudioConfigBuilder()
    .WithMasterVolume(0.9f)
    .WithCrossfadeSeconds(1.5f)
    .WithDuckSource("sfx", new DuckSourceConfig { Ratio = 0.25f })
    .Build();
```

Wire it up (desktop, MonoGame):

```csharp
using Duack;
using Duack.MonoGame;

var library   = AudioLibrary.ScanDirectory(audioRoot);   // SFX/ + Tracks/ convention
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
music.Update(dt);                 // once per frame
```

The same on the web (MonoGame browser-wasm — the head the crossfade sample above runs on); the browser can't list your files, so generate a manifest once and check it in:

```sh
dotnet tool install --global DuackCli
duackcli scan Content/Audio        # writes audio-manifest.json
```

```csharp
using Duack;
using Duack.MonoGame.Web;

var manifest  = AudioLibraryManifestJson.Deserialize(manifestJson);
var library   = AudioLibrary.FromManifest(manifest);
var playlists = library.BuildPlaylists();    // same auto playlists as desktop

var music = new MusicManager(
    // contentRoot must point at Tracks/ — the backend default predates the two-directory convention and 404s under the standard layout
    new MediaPlayerMusicBackend(new AudioElementMediaPlayerHost(), contentRoot: "Content/Audio/Tracks"),
    new MusicPlaylistController(playlists), config.Music, masterVolume: config.Buses[BusNames.Master].Volume);

// One-shot cues: WebAudio, URLs relative to the app root
var sfxUrls = library.Sfx.Select(cue => new KeyValuePair<string, string>(cue, $"Content/Audio/SFX/{cue}.wav"));
var sfx = new SfxManager(library, new WebAudioSfxBackend(new WebAudioNative(), sfxUrls), music,
    masterVolume: config.Buses[BusNames.Master].Volume,
    sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
    sfxConfig: config.Sfx);

music.Update(dt);                 // same update code as desktop
```

Building a KNI/Blazor head instead? Swap the adapter package for `Duack.KNI`, `using Duack.KNI` for `using Duack.MonoGame.Web`, and the host — `new KniMediaPlayerHost()` rides KNI's platform `MediaPlayer` where `new AudioElementMediaPlayerHost()` rides the shared `duack-music.js` bridge. The rest of the wiring is identical.

For everything past the simplest use case — playlists you author yourself, buses, mix states, spatial audio, voice-limit tuning, adapter gotchas — each topic is one self-contained guide in [`duack-skills/`](duack-skills/README.md). Read them yourself, or copy the folder into your AI assistant's skills directory so it works with Duack's real API instead of guessing:

```sh
npx skills add ultimateownsz/Duack
```

## duackcli (optional, build-time only)

Nothing in Duack requires the CLI. For web builds it writes the checked-in `audio-manifest.json` the browser head loads; on desktop it also converts WAV songs to OGG, tags audio roles in the file's own metadata, and normalizes loudness. It runs on your dev machine and never ships to the browser:

```sh
dotnet tool install --global DuackCli
duackcli scan Content/Audio        # writes audio-manifest.json
```

Install the DuackCli version matching your Duack package preview (the CLI tags release in lockstep with library previews). Full command reference: [`duack-skills/cli/SKILL.md`](duack-skills/cli/SKILL.md).

## Need help?

- **Discord** (fastest): https://discord.gg/M2TvCx9zXa
- **Issues**: https://github.com/ultimateownsz/Duack/issues
