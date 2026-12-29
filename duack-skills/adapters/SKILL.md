---
name: adapters
description: "Duack adapters — Duack (core: SoundEffectMusicBackend, SoundEffectSfxBackend, IAudioClip seams), Duack.MonoGame (desktop), Duack.KNI (KNI web: MediaPlayerMusicBackend, WebAudioSfxBackend, localStorage store), Duack.MonoGame.Web (MonoGame.Web: the duack-music.js bridge host). Use when wiring Duack to MonoGame/KNI, implementing IMusicBackend/ISfxBackend, handling web autoplay and completion races, or building a web head."
metadata:
  duack: 0.2.0-preview.1
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.MonoGame.Web
    - Duack.KNI
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.2.0-preview.1). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Adapters

**Where this works**: Desktop and browser/WASM - Duack's core is engine-free; the adapter packages put it on a platform.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease      # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease           # web, KNI host (Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # web, MonoGame.Web host (browser-wasm + WebGL2)
```

**Which web adapter**: the host framework decides. A KNI/Blazor web head uses
`Duack.KNI`; a MonoGame 3.8.7-preview.1 browser-wasm head (the `.Web` samples) uses
`Duack.MonoGame.Web` — its music rides the `duack-music.js` bridge
(`window.DuackAudio.music`, one `<audio>` element) behind
`AudioElementMediaPlayerHost`, and its sfx ride the same WebAudio bridge as KNI
(`window.DuackAudio.sfx`). The JS asset contract below is shared by both.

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
- `KniMediaPlayerHost` — production host over static `MediaPlayer` (the nkast stack, for
  hosts that want it).
- `AudioElementMediaPlayerHost` — the element host over the shared `duack-music.js` bridge
  (the samples ride this one, so both web heads share one audio JS layer).
- `WebAudioSfxBackend` — WebAudio one-shots (overlap music): implements `ISfxBackend`,
  `ISfxVoiceControlBackend`, and `ISfxPositionalBackend` (tracked/panned playback, live
  `SetVoiceMix`/steal), plus `SetBusVolume` and `WarmHttpCache`; disposable.
- `LocalStorageKeyValueStorage` — browser localStorage settings storage.
- `IMediaPlayerHost` / `IWebAudioNative` seams (headless testable).

Completion detection: `OnEnded` event from HTML audio element, with the known race guard
(ended may fire before fade-in of next track is applied; desktop hard-stop + fade-in
semantics must not be assumed on web).

## The framework-free web stack (any MonoGame-family host)

The KNI web stack is framework-free except `KniMediaPlayerHost`: `IWebAudioNative`,
`WebAudioSfxBackend`, `IMediaPlayerHost`, `MediaEndState`, `MediaPlayerMusicBackend` (and
`LocalStorageKeyValueStorage`) compile-link into ANY MonoGame-family host unmodified —
plain `Compile Include` of `src/Duack.KNI/*.cs`, no KNI package reference, no Blazor.
Verified against MonoGame 3.8.7-preview.1's real Web packages (`MonoGame.Framework.Native` +
`MonoGame.Runtime.Browser.WebGL2`, `Microsoft.NET.Sdk.WebAssembly`, `browser-wasm`,
`BrowserGame.RunAsync`) by the exp 17 spike (`exp/monogame-web-head`, #297): a new head is
an adapter, not a rework.

What the host brings itself:

- **SFX**: `WebAudioSfxBackend(new WebAudioNative(), cueUrls)` — the JS bridge
  (`duack-webaudio.js`) serves it; see the JS asset contract below.
- **Music**: the piece KNI gets free (its platform MediaPlayer rides an HTML `<audio>`
  element). A non-KNI host implements `IMediaPlayerHost` over its own bridge — one
  `<audio>` element with play/pause/stop/position/duration/seek and a retry-on-gesture so
  a pre-gesture start goes audible mid-position (the `duack-music.js` prototype,
  `window.DuackAudio.music` in the exp 17 spike). Wire it into the framework-free
  `MediaPlayerMusicBackend`; end detection rides its poll path.
- **Install-before-gesture**: the bridges create their `AudioContext`/element after the
  user gesture that unlocks audio (a Start click), like the KNI head's boot screen —
  not at script load.

## Web-specific concerns

- **FAudio silent failure (MonoGame.Web's device is SDL2 + FAudio).** A MonoGame.Web/FAudio
  device can play loaded clips with NO signal: clips fetched, decoded, instances created,
  zero console errors, zero warnings — and no sound (SDL2's `AudioContext` sits suspended
  until a user gesture; nothing resumes it, and the managed API offers no probe). Do NOT
  ship the `SoundEffect` clip stack against FAudio without a probe; the WebAudio bridge
  sidesteps the device entirely (exp 17 dogfood evidence, #297).
- **The unlock contract.** Audio unlocks from a pointer/key gesture; a gamepad button is
  NOT a user-activation gesture in Chromium, so "press any pad button to start" leaves
  audio locked until a click or key. A track started before the unlock must go audible
  mid-position at the first allowed gesture (the bridge's retry-on-gesture), matching
  MonoGame's documented activation contract.
- **Diagnosability.** Duack's loaders log through `Debug.WriteLine` — invisible in a
  browser. A web head ships a page-visible failure surface (a status line fed by the
  host's startup callbacks, and `DuackAudio.*.state()` for a console bisect probe):
  the next silent failure must be answerable without a debugger.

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

- **Page-to-game commands ride the tick, not the event.** A web head's settings UI must not
  call `[JSExport]` methods synchronously from DOM input events: on a real Firefox drag the
  synchronous calls raced the browser's event delivery — commands landed only intermittently,
  and a delayed event replayed the drag's start value seconds after release, regressing the
  slider (instrumented trace, #297). Queue the value into a slot the game pulls on its own
  tick (the crossfade `.Web` head's `__duackPendingVolume` / `HeadUi.Push` is the reference),
  gate forwarded events on live interaction (an `input` long after pointer activity ended is
  a stale replay), and never write an interacted range input's value while the pointer holds
  it — Firefox aborts the drag; Chromium keeps the value.

- **Raw `Copy` calls never reach MonoGame's staging list.** The host stages startup
  content from the generated `content-manifest.txt`, which walks `@(StaticWebAsset)`
  items: files a head's build copies with a raw `Copy` task are invisible to it, so a
  fresh checkout publishes a site whose `TitleContainer` reads all fail — and the
  game boots on its empty fallback with no visible error (a stale local `obj` cache
  masks it on the dev machine; the maintainer's phone run read 0 tracks, #297).
  Register the copies where MonoGame's manifest generation reads them — the
  crossfade `.Web` head's `AppendAudioToMonoGameContentManifest` append target is
  the reference — and verify every new head on a **fresh clone's publish**, never
  the dev machine's cache.

## JS asset contract (web bridges)

The C# seams are per-adapter; the JS asset contract is the stable part across frameworks -
this is what lets a third framework adopt Duack without reading adapter source.

- **Files**: `duack-webaudio.js` (sfx bridge) and
  `duack-music.js` (the `<audio>`-element music bridge, prototyped on `exp/monogame-web-head`).
  `duack-` prefix, kebab-case, **one file per capability**.
- **Globals**: one namespace, **sub-object per capability** — `window.DuackAudio.sfx`,
  `window.DuackAudio.music` — never a new top-level global per adapter (the flat
  `DuackWebAudio` was retired with the KNI head's bridge unification; MIGRATION.md carries
  the rename). Two
  adapters can never collide; host code reads `DuackAudio.<capability>` uniformly regardless
  of which engine sits above it. Every sub-object exposes `state()` (the console bisect probe).
- **Serving**: from the adapter package's `wwwroot` (`_content/<Package>/duack-*.js`) when
  packaged, or copied into the host's `wwwroot` by the same convention the samples use. The
  MonoGame.Web runtime serves its own host scripts under `_monogame/` and refuses overrides
  there — Duack's bridges live at the app root or under `_content/`, never under `_monogame/`.
- **Gesture contract**: bridges create their audio surfaces only after the user gesture that
  unlocks audio (install-before-gesture), and a refused start retries on the next allowed
  gesture (see the unlock contract above).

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
var host = new AudioElementMediaPlayerHost();   // or KniMediaPlayerHost (nkast stack)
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
