---
name: cli
description: Duack CLI (tools/DuackCli) — duackcli convert, scan, normalize commands, NAudio/OggVorbisEncoder (desktop-only tooling). Use when converting WAV to OGG, scanning audio manifests, or normalizing loudness.
metadata:
  duack: 0.1.0-preview.7
  packages:
    - DuackCli
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.7). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack CLI

**Where this works**: Desktop-only tooling (NAudio/OggVorbisEncoder) - it converts and scans your content files at build time, not at runtime.

Install the tool this feature needs:

```sh
dotnet tool install --global DuackCli
```

`tools/DuackCli` is desktop-only .NET. NAudio and OggVorbisEncoder live here only — never
referenced by `src/` or `samples/`. Ships commands: `convert`, `scan`, `normalize`.
The CLI references the `Duack` core package.

## Commands

### `duackcli convert <contentDir> <outDir> (--playlists <file> | --all) [--quality <0..1>] [--force]`

WAV -> OGG for web. One of `--playlists <file>` or `--all` is required (they are mutually
exclusive). With a playlist, the playlist is the authoritative song list and SFX stay WAV;
`--all` converts every WAV.
A content directory may also hold pre-encoded `.ogg` files (a cue with no WAV master):
`convert` copies them through verbatim (`copied=` in the summary). Outputs newer than their
source are skipped.

Convention: keep WAV masters in a gitignored `_masters/` directory (sibling to `Content/`) and
convert into `Content/Audio/Tracks/` (OGG) so the committed tree only ships the encoded tracks.
SFX masters stay as WAV in `Content/Audio/SFX/`. Normalize masters first
(`duackcli normalize _masters _masters_normalized`) when equal loudness across tracks matters.

```
dotnet run --project tools/DuackCli -- convert <app>/Content/Audio/_masters <app>/Content/Audio/Tracks --all
```

### `duackcli scan <audioRoot> [--out <file>]`
Writes `<audioRoot>/audio-manifest.json` (or `--out`) from the two-directory layout. Exits 1
on missing root. Warns (without failing) about files the loader can never open (wrong type
or upper-cased extension), and about audio in `SFX/` running at least 30 s
(`AudioDuration.SfxDurationWarningThreshold`) - almost always a misfiled music track. The
warning reads WAV chunk sizes and OGG page granule positions (Vorbis and Opus, header
arithmetic, no decode); it never reclassifies a cue or alters the manifest.

### `duackcli normalize <dir> [<outDir>]`
Measures each WAV track's RMS/peak loudness, reports the loudest track, and (when an output
directory is given) writes gain-normalized WAV copies so every track matches the loudest
track's RMS level. Aliases: `loudness`, `analyze`, `analyse`, `measure`, `loudnorm`.

## Installation

Install the published tool (no clone needed):

```
dotnet tool install --global DuackCli
duackcli <command>
```

From a clone of this repository (contributors):

```
dotnet run --project tools/DuackCli -- <command>
```

## Tooling rules

- Tools target desktop .NET only.
- Never referenced by `src/` or `samples/`.
- Editor-adjacent mixer UI stays in the host game — not part of Duack tools.

## Tips

- convert keeps SFX as WAV (web decodes WAV fine for short clips); tracks become OGG.
- scan output is the checked-in manifest web hosts read at runtime.

See also: `audio-library`, `config`.

