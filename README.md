[![Discord](https://img.shields.io/discord/586997072373481494?logo=discord&style=social)](https://discord.gg/M2TvCx9zXa)
[![Keep Android Open](https://img.shields.io/badge/Keep_Android_Open-keepandroidopen.org-3DDC84?logo=android&logoColor=white)](https://keepandroidopen.org)

# Duack

Not duck, not quack. Duack.

An audio library for MonoGame, KNI, and FlatRedBall games — crossfades, ducking,
playlists, buses, and volume control, all configured in code. No editor, no mixer
graph, no content pipeline beyond your audio files.

> [!IMPORTANT]
> Duack ships as a **preview** release: the API may change between versions.

[NuGet previews](https://www.nuget.org/packages?q=Duack): `Duack` (core) ·
`Duack.MonoGame` (desktop) · `Duack.KNI` (web, KNI/Blazor host) ·
`Duack.MonoGame.Web` (web, MonoGame 3.8.7-preview browser-wasm host) ·
`DuackCli` (desktop-only build tool)

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The packages
multi-target `net8.0` and `net10.0`, so games still on .NET 8 (e.g. FlatRedBall 1)
can reference them without retargeting.

Install the core plus the adapter for your target:

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (Duack.KNI or Duack.MonoGame.Web for the browser)
```

Put your audio files in two folders; that's the whole setup. No cue
registration, no content pipeline step (case-sensitive: `SFX`/`Tracks`,
lowercase extensions):

```
Content/Audio/
  SFX/       # one-shots (wav preferred)
  Tracks/    # loops and songs (ogg preferred)
```

Author the mix in code — buses, duck sources, crossfade length, voice limits,
everything lives on the builder:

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

Building for the browser? The host decides the adapter: a KNI/Blazor head uses
`Duack.KNI`, a MonoGame browser-wasm head uses `Duack.MonoGame.Web`. Browsers
cannot list your files, so generate a manifest once and check it in
(`duackcli scan`, below); the wiring for each web head — including the autoplay
gesture rule — is in [`duack-skills/adapters/SKILL.md`](duack-skills/adapters/SKILL.md).

## The rest of the manual

Every topic is one self-contained guide in [`duack-skills/`](duack-skills/README.md):
config, buses, crossfade, ducking, playlists, mix states, cue variation,
spatial SFX, voice limiting, player settings, adapters, the CLI, and a
core quick reference. They are the single source of truth, kept current with
each preview — read them yourself, or copy them into your project so your AI
coding assistant works with Duack's real API instead of guessing:

```sh
npx skills add ultimateownsz/Duack
```

Playlists beyond the auto-built ones (a battle sequence of intro → loop →
victory, repeat modes, shuffle): `duack-skills/playlists/SKILL.md`.
The full config surface: `duack-skills/config/SKILL.md`.

## Samples

Each sample is a complete runnable demo built on the library — open the source
to see real usage patterns.

|                                                                                | Sample                                                                                                                                      | Play                                                       |
|--------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------|
| <img src="docs/screenshots/crossfade.png" alt="Crossfade sample" width="1022"> | **[Crossfade on MonoGame.Web](samples/Crossfade/Duack.Sample.Crossfade.Web)** <br>Identical crossfade behavior across Chromium and Firefox. | [▶ Try in browser](https://ultimateownsz.github.io/Duack/) |

> [!IMPORTANT]
> The web demos need one gesture before sound plays — browsers suspend audio
> until a real user interaction: a click, a keypress, or a gamepad button.

## duackcli (optional, build-time only)

Nothing in Duack requires the CLI. For web builds it writes the checked-in
`audio-manifest.json` the browser head loads; on desktop it also converts WAV
songs to OGG, tags audio roles, and normalizes loudness. It runs on your dev
machine and never ships to the browser:

```sh
dotnet tool install --global DuackCli
duackcli scan Content/Audio        # writes audio-manifest.json
```

Install the DuackCli version matching your Duack package preview (the CLI tags
release in lockstep with library previews). Full command reference:
[`duack-skills/cli/SKILL.md`](duack-skills/cli/SKILL.md).

## Need help?

- **Discord** (fastest): https://discord.gg/M2TvCx9zXa
- **Issues**: https://github.com/ultimateownsz/Duack/issues
