---
name: playlists
description: Playlists in Duack — PlaylistConfig, PlaylistDefinition, PlaylistTrack, Repeat/Shuffle modes, MusicPlaylistController sequencing, bag-style shuffle via MarbleBag, auto-build from AudioLibrary, and crossfade integration. Use when authoring multi-track sequences, shuffle, loop behavior, or playlist-driven music.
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

# Duack — Playlists

**Where this works**: Desktop and browser/WASM - sequencing runs in the core (`MusicPlaylistController`); adapters only report completion.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM (KNI/Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # browser/WASM (MonoGame.Web preview)
```

Playlists are backend-agnostic: `MusicPlaylistController` owns sequencing decisions; adapters
only report completion. Never use engine `MediaQueue`/`MediaPlayer` playlist state (not
modifiable at runtime, absent on web).

## Data model

```csharp
public class PlaylistTrack { string Name; string Context; float? FadeInSeconds; float? FadeOutSeconds; bool Repeat; }
public class PlaylistDefinition
{
    List<PlaylistTrack> Tracks;
    PlaylistRepeatMode Repeat;   // Off, Playlist, Track
    PlaylistShuffleMode Shuffle; // Off, Bag
}
public class PlaylistConfig { Dictionary<string, PlaylistDefinition> Playlists; bool TryGet(name, out def); }
```

## Modes

- `PlaylistRepeatMode.Off` — stop after last track (or shuffle cycle).
- `PlaylistRepeatMode.Playlist` — loop whole playlist forever.
- `PlaylistRepeatMode.Track` — loop current track forever until skipped.
- `PlaylistShuffleMode.Off` — authored order.
- `PlaylistShuffleMode.Bag` — `MarbleBag<int>`: every track once per cycle, random order, no
  back-to-back repeat across cycle boundary.
- `PlaylistTrack.Repeat` — hold just that track: it loops on natural completion regardless of
  the playlist-level mode (the "track intro -> loop" pattern; author it with
  `.Track("battle-loop", "Battle", repeat: true)`). `Next()` breaks the loop; the flag is
  ignored while a bag shuffle draws order.

## Authoring in code

```csharp
var playlists = new PlaylistConfigBuilder()
    .WithPlaylist("battle-sequence", p => p
        .Track("battle-intro", "Battle")
        .Track("battle-loop",  "Battle", repeat: true)
        .Track("victory",      "Battle")
        .Repeat(PlaylistRepeatMode.Off)
        .Shuffle(PlaylistShuffleMode.Off))
    .WithPlaylist("overworld", p => p
        .Track("overworld", "Overworld", fadeInSeconds: 0.4f, fadeOutSeconds: 0.25f)
        .Repeat(PlaylistRepeatMode.Track))
    .Build();
```

## Authoring playlist names

Where a playlist name comes from decides how to address it:

- **Auto-built playlists** (`BuildPlaylists`, one per discovered track and named after
  it) are addressed with strings or a constants class. Their names come from the audio
  root (or the checked-in manifest on web), so a dropped track creates a new addressable
  playlist with no code change — a closed enum would force a recompile per new track and
  defeat the drag-and-drop flow.
- **Hand-authored playlists** (`battle-sequence`, a custom all-tracks playlist) exist
  only in your `WithPlaylist` call and your `Play` call — the same two-site shape as mix
  states — and fit a game-side enum adapter, the same pattern the `mix-states` skill
  documents:

```csharp
public enum GamePlaylist { BattleSequence }

public static class GamePlaylistAudio
{
    public static string Name(this GamePlaylist playlist)
        => playlist.ToString().ToLowerInvariant();
    public static void Play(this MusicManager music, GamePlaylist playlist, float? fadeInSeconds = null)
        => music.Play(playlist.Name(), fadeInSeconds);
}

// authoring — the same .Name() mapping on both sides, so they cannot drift:
new PlaylistConfigBuilder()
    .WithPlaylist(GamePlaylist.BattleSequence.Name(), p => p
        .Track("battle-intro", "Battle")
        .Track("battle-loop",  "Battle")
        .Repeat(PlaylistRepeatMode.Off));

// runtime — no raw strings at the call site:
music.Play(GamePlaylist.BattleSequence, fadeInSeconds: 1.5f);
```

  The closed set gives compile-time typo safety and a missing-member check
  (`Enum.GetValues` against the playlist table at startup); the core API takes
  strings either way. Auto-built playlists stay out of the enum on purpose:
  they must keep appearing when you drop a track in, with no recompile.

## Controller

```csharp
var controller = new MusicPlaylistController(playlists, random /*optional*/);
var manager = new MusicManager(backend, controller, config.Music);

manager.Play("battle-sequence");                // starts from top, triggers crossfade
manager.Play("battle-sequence", fadeInSeconds: 1.0f); // optional fade in (overrides track fade)
manager.Next();                                // skip track (breaks track-repeat)
manager.Stop();                                // stop, no TrackCompleted event
manager.Stop(fadeOutSeconds: 0.5f);            // stop with fade out (uses track fade if null)
```

Properties: `IsPlaying`, `CurrentPlaylistName`, `CurrentTrack`.

Events: `TrackCompleted` (raised after advance; handler sees successor or null).

## Completion flow

Adapter fires `IMusicBackend.TrackEnded` when active track ends → `MusicManager` calls
`controller.NotifyTrackCompleted()` → controller advances per repeat/shuffle → raises
`TrackCompleted` → manager begins transition (crossfade) on next `Update`.

`Repeat=Track` loops the same track: manager restarts playback itself (fade-out→swap→fade-in
on web, or restart with fade-in on desktop overlap path).

## Auto-build from AudioLibrary

```csharp
var library = AudioLibrary.ScanDirectory("Content/Audio");
var playlists = library.BuildPlaylists(new AudioLibraryPlaylistOptions
{
    AllTracksPlaylistName = "music",          // bag-shuffled all-tracks playlist
    SingleTrackRepeat = PlaylistRepeatMode.Track,
    AllTracksRepeat = PlaylistRepeatMode.Playlist,
    AllTracksShuffle = PlaylistShuffleMode.Bag,
    ContextForTrack = name => name == "battle" ? "Battle" : "Overworld"
});
```

Produces one single-track looping playlist per discovered track (addressed by track name) plus
an all-tracks bag-shuffled playlist (default name "music"). Name collision with a track throws.

Also `library.ToPlaylist(context, repeat, shuffle)` for a single looping playlist of all tracks.

## Standalone playlist files (JSON round-trip)

Playlists are not part of `AudioConfig` (the authored config is code-first; the JSON
config embedding was removed with #10). A playlist travels as its own file, read and
written through `PlaylistJson` — source-generated, so AOT/WASM safe, and the same
format the CLI's `duackcli convert` uses:

```csharp
var json = PlaylistJson.Serialize(playlists);   // the standalone playlist file format
var restored = PlaylistJson.Parse(json);        // or TryParse for untrusted input

// playback wiring: the controller owns sequencing, MusicManager plays it
var controller = new MusicPlaylistController(restored);
var music = new MusicManager(backend, controller, musicConfig);
```

## Crossfade integration

Playlist advancement applies the existing crossfade curve (`CrossfadeSeconds`). Ducking stays
audible and correct mid-transition. See `crossfade`.

## Edge cases

- Unknown/empty playlist → controller stops and stays idle (no throw), and raises
  `PlaylistFellBack` (forwarded by `MusicManager`) with the requested name — the
  report that a typo stopped the music instead of a silent halt.
- `Play(null)` throws `ArgumentNullException`.
- Empty library → `BuildPlaylists` yields no playlists.
- Playlist names and track names are different name spaces; a playlist may share a
  string with a track (the auto-built scene playlists deliberately do). Author
  them through consumer constants classes (`static class PlaylistNames` /
  `TrackNames`, the `BusNames` discipline) so the two uses stay rename-safe —
  constants document intent; only `MusicManager.CurrentPlaylistName` guards play
  correctly for multi-track playlists.

## Studio & broadcast concepts

- **Playlist**: The playlist concept comes from broadcast and sequencing (radio rotations / broadcast playlists, whereas DAWs historically use *sessions*). Duack retains `Playlist` as the explicit term for authoring multi-track loops and rotations.
- **Context**: Represents the **scene / snapshot** or saved console mix state (similar to scene memory on digital mixing consoles like Yamaha/X32, or snapshots in DAWs/mixers). Each track or game situation declares its context (e.g., `"Overworld"`, `"Battle"`), scaling music levels according to the active snapshot.

See also: `crossfade`, `audio-library`, `audio-core`.
