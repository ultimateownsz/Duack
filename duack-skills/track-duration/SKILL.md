---
name: track-duration
description: Optional consumer-side pattern for reporting track duration to Duack via MusicManager.Duration and MusicManager.Position, since Duack core does not probe audio files. Use when building a now-playing timer UI that needs elapsed/total time.
metadata:
  duack: 0.1.0-preview.9
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.KNI
    - Duack.MonoGame.Web
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.9). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Track Duration (consumer-side)

**Where this works**: Desktop and browser/WASM, with different readback: the web head never reports a duration (elapsed-only UI); desktop seek needs the `ISeekableAudioClip` capability in your clip library.

Install the core package (the readback lives on `MusicManager`); add the adapter
for the target head you run:

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM (KNI/Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # browser/WASM (MonoGame.Web preview)
```

Duack core exposes playback position and duration on `MusicManager`:

```csharp
public TimeSpan Position { get; }     // zero when nothing is audible
public TimeSpan Duration { get; }     // zero when unknown
public bool SupportsSeek { get; }     // can Seek move the audible position on this backend?
public bool Seek(TimeSpan position);  // false = dropped, nothing changed
```

Do not roll your own duration prober. `IAudioClip.DurationSeconds` and
`IMusicBackend.Position`/`Duration` are the supported surfaces — a game that parses OGG/WAV
headers itself to size a now-playing UI duplicates what these report (and drifts from the
decoder's real numbers). A production game deleted its own OGG/WAV probers once these
shipped (exp 17 dogfood, #297).

## Backend capabilities

- **Web (`MediaPlayerMusicBackend` — KNI and MonoGame.Web)**: `Position` reads the platform
  player (the element's `currentTime`). `Duration` reads it too; on the
  `AudioElementMediaPlayerHost` (both samples' host) the element's `duration` populates the
  readback, while the nkast `KniMediaPlayerHost` never populates `Song.Duration` on BlazorGL
  (the element's `duration` is not surfaced anywhere in the chain - no `nkMedia.GetDuration`, no
  wrapper property, no strategy mapping), so the readback there is zero: a now-playing UI on
  web falls back to elapsed-only. `SupportsSeek` is true — `Seek` rides the browser `<audio>`
  element (`fastSeek`), so resume works.
- **Desktop (MonoGame / `SoundEffectMusicBackend`)**: a `SoundEffectInstance` cannot seek, but the
  clip's fully decoded buffer can — the desktop backend seeks by decode-from-offset: implement
  the `ISeekableAudioClip` capability in your clip library (`CreateInstance(TimeSpan)` decodes
  from the offset; `Release(instance)` frees the transient buffer) and `SupportsSeek` becomes
  true. Without the capability, `SupportsSeek` is false, `Position` is the backend's frame
  clock, `Duration` comes from `IAudioClip.DurationSeconds`, and `Seek`/a resume position are
  reported no-ops (the track restarts from its top; the track+index resume still works). The
  offset decode costs a decode-and-discard of the skipped portion for OGG — right for rare
  context-resume seeks, wrong for a scrub UI.

## Resuming a context

Capture `manager.Position` (plus playlist and track index) when leaving a context, then

```csharp
music.Play(playlistName, startIndex, startPosition: capturedPosition);
```

Check `music.SupportsSeek` first if an exact resume matters; without it you still get the right
track, just from its start.

## Now-playing UI without a seekable backend

To show `mm:ss / mm:ss` on desktop, implement `IAudioClip.DurationSeconds` in the game's clip
library (e.g. NVorbis `TotalSamples / SampleRate` for OGG, RIFF `dataBytes / byteRate` for WAV)
and read `manager.Position` / `manager.Duration` directly. Update only when the track changes or
a transition begins (loop restart).
