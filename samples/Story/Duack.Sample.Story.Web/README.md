# Duack.Sample.Story.Web — Game Demo

Self-contained Blazor WebAssembly **Game demo** for Duack's KNI (web) adapter. No additional engine
dependency — it drives `Duack.KNI.MediaPlayerMusicBackend` (platform `MediaPlayer`, an HTML
`<audio>` element on BlazorGL) directly with a render-loop timer. The storyline itself is the
sample's own engine-free `samples/Story/Duack.Sample.Story.Core` (the same `StoryController` the desktop head
uses); story cues now play through `WebAudioSfxBackend`, so one-shots overlap the music track
while `DuckMixer` dips the music volume.

For an isolated look at crossfading behavior, see [the crossfade sample](../../crossfade/Duack.Sample.Crossfade.Web) (**Crossfade demo**).

## Run

Requires the .NET 10 SDK with the WASM build tools:

```
dotnet run --project samples/Story/Duack.Sample.Story.Web -c Release
```

Then open the launched URL (e.g. https://localhost:5000) and click a button.

> **Browser autoplay:** browsers suspend audio until a real user gesture. "Start" is
> that gesture — playback starts on the first click. This is documented, not worked around
> silently.

## What it demonstrates

- **The same storyline as the desktop sample, from the same code**: the shared
  `StoryController` (walk → notice → dialog → battle → loop) auto-plays on its timers —
  the demo is non-interactive, and the "Start" click only satisfies the browser's
  autoplay gesture. Scene music switches crossfade through the KNI backend exactly as
  desktop crossfades through the MonoGame one — one shared core, two playback adapters —
  and each scene switch writes one bus readback line to the debug stream.
- **Manifest-driven discovery**: browsers cannot enumerate directories, so the page fetches
  `wwwroot/Content/Audio/audio-manifest.json` (a build-time copy of the sample's own
  manifest, `duackcli scan samples/Story/Duack.Sample.Story/Content/Audio`) and rebuilds
  the same `AudioLibrary` the desktop sample scans live. One button per discovered track
  plus the auto-built `music` bag-shuffle playlist.
- Code-first config via `SampleAudio` in the shared core (no JSON required for the mix itself).
- `MusicPlaylistController` + `MusicManager` driving `Duack.KNI.IMusicBackend` over the
  platform player, including the single-instance fade-out/switch/fade-in crossfade.
- **Story cues play through `WebAudioSfxBackend`** (WebAudio `AudioBufferSourceNode`), so
  one-shots overlap the music track while `DuckMixer` dips the music volume — the same mix
  reaction as desktop, including the `MarbleBag<string>` hit-cue variation.
- Browser settings store wired via `WebPlayerSettingsStore` + `LocalStorageKeyValueStorage`
  (the `Duack.KNI` localStorage seam).

## Content

This head authors no audio. The sample's tracks (`overworld`, `battle`, `hospital`) live
in its own Content tree - `samples/Story/Duack.Sample.Story/Content/Audio/Tracks/` - and
the build copies them into `wwwroot/Content/Audio/` (Blazor serves static files only from
wwwroot). The gitignored WAV masters ride the same tree; to keep the tracks at equal
loudness, normalize the masters first:

```
dotnet run --project tools/DuackCli -- normalize samples/Story/Duack.Sample.Story/Content/Audio/_masters samples/Story/Duack.Sample.Story/Content/Audio/_masters_normalized
dotnet run --project tools/DuackCli -- convert samples/Story/Duack.Sample.Story/Content/Audio/_masters_normalized samples/Story/Duack.Sample.Story/Content/Audio/Tracks --all
```

After changing the tracks, regenerate the sample's manifest:

```
dotnet run --project tools/DuackCli -- scan samples/Story/Duack.Sample.Story/Content/Audio
```

To swap in real audio, see `samples/AUDIO_ATTRIBUTIONS.md`.

