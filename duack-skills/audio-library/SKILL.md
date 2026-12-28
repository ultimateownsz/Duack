---
name: audio-library
description: Duack's two-directory audio convention — AudioLibrary classification/scan, CandidatePaths, ToPlaylist/BuildPlaylists, AudioLibraryManifest for web hosts, duackcli scan. Use when organizing audio files, scanning content, supporting web manifests, or wiring cue names without hand-registration.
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

# Duack — Audio Library (Two-Directory Convention)

**Where this works**: Desktop and browser/WASM - scanning and playlists run in the core; the web head reads an `AudioLibraryManifest` instead of the content folder.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM (KNI/Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # browser/WASM (MonoGame.Web preview)
```

Audio root holds `SFX/` (small one-shots, wav preferred) and `Tracks/` (loops/songs, ogg
preferred). Dropping a file in is all it takes — no cue registration by hand.



## Classification

- `AudioLibrary.FromFiles(IEnumerable<string> relativePaths)` — classify relative paths.
- `AudioLibrary.ScanDirectory(audioRoot)` — scan live (desktop). Missing subdir = empty side;
  missing root throws.
- Case-SENSITIVE: `SFX`/`Tracks`, lowercase extensions only. Web hosts 404 on mismatch.

Extensions:
- SFX: `.wav`, `.ogg`
- Tracks: `.ogg`, `.wav`
- Legacy flat: `.ogg`, `.wav` (final fallback)

Only direct children of convention dirs count; root files, unknown dirs, nested paths,
unsupported types, dotfiles ignored. Cue name = filename without extension, sorted/deduped.

### The DUCK role tag (tag first, directory fallback)

A file can carry its role in its own metadata - the normative spec is the bundled
[`references/role-tag-spec.md`](references/role-tag-spec.md) (load it only when you need the
format detail):

- WAV: a `LIST/INFO` sub-chunk `DUCK` with the value `track` or `sfx`.
- OGG Vorbis/Opus: a Vorbis comment field `DUCK=track` / `DUCK=sfx`.

Roles resolve in order - **first match wins**: the DUCK tag, then playlist
membership (converter tooling), then the directory convention. A tagged track in
`SFX/` classifies as a track wherever it sits; an untagged file keeps the
directory convention, byte-identical to before. `DUCK=spatial` is reserved:
recognized, honored by nothing, warned at scan. Use `AudioRoleTag` constants
(`FieldName`, `Parse`) instead of typing the strings.

```csharp
var warnings = new List<string>();
var library = AudioLibrary.ScanDirectory(root, warnings);  // optional warning collector
foreach (var entry in library.Entries)                      // role + what decided it + physical path
    Console.WriteLine($"{entry.Cue}: {entry.Role} via {entry.ClassifiedBy} at {entry.Path}");
// a tag-classified cue probes its physical path first:
// library.CandidatePaths("battle")[0] == "SFX/battle.wav" for a tagged track in SFX/
```

A tagged track joins `ToPlaylist`/`BuildPlaylists` exactly like a
directory-discovered one - role decides set membership, playlists read sets.

**Desktop scans live and ships no manifest** - the manifest is the web head's
stand-in for the directory walk, not the feature itself.

## Querying

```csharp
library.Sfx;            // IReadOnlyList<string>
library.Tracks;         // IReadOnlyList<string>
library.IsSfx(name);
library.IsTrack(name);
library.CandidatePaths(name);  // ordered relative probe paths (owning dir first, flat last)
```

## Playlists from library

```csharp
library.ToPlaylist(context, repeat, shuffle);   // one looping playlist of all tracks
library.BuildPlaylists(options);                 // per-track + all-tracks bag-shuffled
```

`BuildPlaylists` options (`AudioLibraryPlaylistOptions`): `AllTracksPlaylistName` (default
"music", null/blank skips; collision with track throws), `SingleTrackRepeat`,
`AllTracksRepeat`, `AllTracksShuffle`, `ContextForTrack`.

## Web manifest

Browsers can't enumerate directories. `duackcli scan <audioRoot>` writes `audio-manifest.json`.

```csharp
AudioLibraryManifest manifest = library.ToManifest();
AudioLibrary library = AudioLibrary.FromManifest(manifest);
```

Manifest: snake_case (`schema_version`, `sfx`, `tracks`), source-generated (AOT-safe),
missing stamp reads as current, future stamp preserved, unknown fields survive load→save,
explicit null lists normalize to empty, malformed JSON throws `JsonException`. Schema 2 adds
per-cue `entries` (`role`, `classified_by`, `path`); version 1 manifests load unchanged - the
entries map is additive and a `FromManifest` library probes a tag-classified cue's physical
path exactly like a live scan.

Upgrading a version 1 manifest: re-run `duackcli scan <audioRoot>` with the preview.8+ tool -
it stamps `schema_version: 2` and writes the per-cue `entries` map in place (`--out` for a
copy). Nothing else changes; nothing is forced - v1 keeps loading, but a tag-classified cue
needs the entries map to be probed at its physical path instead of 404ing on a web host, so
regenerate once per tree when tags enter your authoring flow (#247).

## Web host wiring

```csharp
// fetch the build-copied wwwroot/Content/Audio/audio-manifest.json
var manifest = AudioLibraryManifestJson.Deserialize(json);
var library = AudioLibrary.FromManifest(manifest);
```

## Candidate paths & legacy flat

`CandidatePaths` returns owning convention dir first, then legacy flat `{name}.ogg|.wav` last,
so existing flat content keeps loading unchanged. `SoundEffectClipLibrary`
uses `CandidateUris` with exact legacy order when no library supplied.

## duackcli scan

```
duackcli scan <audioRoot> [--out <file>]
```
Writes `<audioRoot>/audio-manifest.json` (or `--out`). Exits 1 on missing root. Warns (no
fail) about files the loader can never open (wrong type or upper-cased extension).

## Tips

- Classification is case-sensitive on purpose — don't lowercase.
- `ScanDirectory` throws on missing root; missing subdir is fine.
- Manifest round-trips through `ToManifest`/`FromManifest`.

See also: `playlists`, `cli`, `audio-core`.
