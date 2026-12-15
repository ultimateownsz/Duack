---
name: adapters
description: "Duack adapters — Duack (core: SoundEffectMusicBackend, SoundEffectSfxBackend, IAudioClip seams), Duack.MonoGame (SoundEffectClipLibrary, SoundEffectAudioClip), and Duack.KNI (MediaPlayerMusicBackend, WebAudioSfxBackend, localStorage store). Use when wiring Duack to MonoGame/KNI, implementing IMusicBackend/ISfxBackend, or handling web autoplay and completion races."
metadata:
  duack: 0.1.0-preview.6
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.KNI
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.6). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Adapters

**Where this works**: Desktop and browser/WASM - Duack's core is engine-free; the adapter packages put it on a platform.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM
```

Adapters are thin: no mixing logic. If logic is needed in two adapters, it belongs in core.

## IMusicBackend contract

```csharp
public interface IMusicBackend
{
    bool SupportsOverlap { get; }
    void PlayTrack(string trackName, float initialVolume, float pitch);
    void SetActiveVolume(float volume);
    void SetOutgoingVolume(float volume);
    void StopOutgoing();
    void Stop();
    bool IsTrackPlaying { get; }
    event EventHandler? TrackEnded;
    void Update(float deltaSeconds);
}
```

## Duack.MonoGame (desktop, overlap)

- `SoundEffectMusicBackend(IAudioClipLibrary clips)` (now in `Duack` core) — `SupportsOverlap = true`. Two tracks
  overlap during crossfade (outgoing + incoming equal-power). Plays tracks non-looped;
  looping is a playlist concern.
- `SoundEffectSfxBackend(IAudioClipLibrary)` (now in `Duack` core) — `ISfxBackend` over clip library: non-looping
  instance per cue, pitch/volume clamped to engine ranges, finished instances reaped on next
  play, `Dispose` stops everything.
- `SoundEffectClipLibrary` — clip resolver with `AudioLibrary` candidate paths; optional
  `AudioLibrary` so probes follow `CandidatePaths`; exact legacy flat order when omitted.
  `CandidateUris` helper pins both.
- `SoundEffectAudioClip` / `SoundEffectAudioInstance` (Duack.MonoGame) and the `IAudioClip` /
  `IAudioInstance` / `IAudioClipLibrary` seams (now in `Duack` core) — headless testable.
- Settings store: `FilePlayerSettingsStore` (default).

Completion detection: poll `SoundEffectInstance.State` in per-frame update.

## OGG decode (KNI / NVorbis)

KNI's `SoundEffect.FromStream` parses RIFF WAV only, so OGG must be decoded to PCM WAV
before playback (Duack does this in `OggPcmWav.Decode` using NVorbis; game code that
rolls its own loader must do the same).

**Pitfall — `VorbisReader.TotalSamples` underestimates.** NVorbis's reported total can be
less than the samples actually decoded (VBR streams, odd container layouts). A decoder that
pre-allocates `44 + TotalSamples * channels * 2` bytes and writes by index will overflow
(`IndexOutOfRangeException`) on the first attempt and may only succeed on a retry by luck.
`OggPcmWav.Decode` handles this by (a) adding a `4096 * channels * 2` byte slack to the
initial allocation and (b) growing the buffer on demand before each write chunk, then
trimming to the actual payload size so `SoundEffect.FromStream` does not read trailing zeros.
Any custom decoder must do the same.

## Duack.KNI (web, sequenced)

- `MediaPlayerMusicBackend(IMediaPlayerHost host)` — `SupportsOverlap = false`. Single-track
  player: fade-out → swap → fade-in (total = CrossfadeSeconds). `MusicTransitionSequencer`.
- `KniMediaPlayerHost` — production host over static `MediaPlayer`.
- `WebAudioSfxBackend` — WebAudio one-shots (overlap music): implements `ISfxBackend`,
  `ISfxVoiceControlBackend`, and `ISfxPositionalBackend` (tracked/panned playback, live
  `SetVoiceMix`/steal), plus `SetBusVolume` and `WarmHttpCache`; disposable.
- `LocalStorageKeyValueStorage` — browser localStorage settings storage.
- `IMediaPlayerHost` / `IWebAudioNative` seams (headless testable).

Completion detection: `OnEnded` event from HTML audio element, with the known race guard
(ended may fire before fade-in of next track is applied; desktop hard-stop + fade-in
semantics must not be assumed on web).

## Web-specific concerns

- Browser autoplay: `AudioContext`/`MediaPlayer` must resume from a real first gesture.
  Document in README; do not solve silently.
- Web sample uses manifest-driven music (no directory enumeration).
- `OperatingSystem.IsBrowser()` gates browser-only behavior; the core has no authored-config
  JSON document (`AudioConfig` is code-first), so browser hosts read playlists and manifests
  through `PlaylistJson` and `AudioLibraryManifestJson`.
- **The game clock races the wall clock on slow hosts.** KNI's default fixed timestep drains
  a slow host tick into up to ~29 catch-up updates of `TargetElapsedTime` each, so a browser
  delivering rAF at a few fps runs the simulation 8-16x faster than the wall clock - fades
  compress and transition UIs flicker. Run the web head at variable timestep
  (`IsFixedTimeStep = false`): exactly one update per tick with the real elapsed time, so
  `MusicManager.Update(dt)` always advances by wall-clock seconds on every browser.
- **Debug builds interpret - and only Chromium gets the interpreter.** A Debug build or
  Development environment serves the debug runtime so DevTools can step; only Chromium
  supports that protocol, so Chromium runs the WASM interpreter (several times slower ticks)
  while Firefox gets the JIT and masks the whole difference. The giveaway is the
  `Debugging hotkey: Shift+Alt+D` console line; verify timing work in Release.
  The per-frame UI consequences (render batches landing late, interacted inputs keeping
  their DOM value) are the crossfade skill's browser pitfalls section.

## Wiring example

Desktop:
```csharp
var clips = new SoundEffectClipLibrary(library);
var musicBackend = new SoundEffectMusicBackend(clips);
var sfxBackend = new SoundEffectSfxBackend(clips);
var manager = new MusicManager(musicBackend, controller, config.Music);
var sfx = new SfxManager(library, sfxBackend, manager, sfxConfig: config.Sfx);
```

Web:
```csharp
var host = new KniMediaPlayerHost();
var musicBackend = new MediaPlayerMusicBackend(host, contentRoot: "Content/Audio/Tracks");
var manager = new MusicManager(musicBackend, controller, config.Music);
// one-shot SFX ride WebAudio: new WebAudioSfxBackend(new WebAudioNative(), sfxUrls),
// with cue URLs relative to the app root (see the audio-core skill's web wiring)
```

## Rules

- Adapters must be thin: no mixing logic.
- Logic needed in two adapters belongs in core.
- Adapters reference `src/Duack` + one engine framework with wide version range (e.g.
  `MonoGame.Framework.DesktopGL` `3.8.*`), never pinned.

See also: `audio-core`, `crossfade`, `audio-library`.
