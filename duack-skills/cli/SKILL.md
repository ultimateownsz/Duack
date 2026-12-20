---
name: cli
description: Duack CLI (tools/DuackCli) — duackcli convert, scan, normalize, tag, untag commands, NAudio/OggVorbisEncoder (desktop-only tooling). Use when converting WAV to OGG, scanning audio manifests, tagging audio roles, or normalizing loudness.
metadata:
  duack: 0.1.0-preview.9
  packages:
    - DuackCli
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.9). If your installed package is newer,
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
exclusive). With a playlist, the playlist is the authoritative song list and SFX stay WAV - and a
track-tagged WAV is a song too (the DUCK role tag is one more song-set source, so a tagged
track converts even without a playlist entry naming it); a converted OGG carries its source's
role tag in the Vorbis comment, so the file stays the classification truth;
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

### `duackcli scan <audioRoot> [--out <file>] [--report <file>] [--strict]`
Writes `<audioRoot>/audio-manifest.json` (or `--out`) from the two-directory layout. Exits 1
on missing root. Warns (without failing) about files the loader can never open (wrong type
or upper-cased extension), and about audio in `SFX/` running at least 30 s
(`AudioDuration.SfxDurationWarningThreshold`) - almost always a misfiled music track. The
warning reads WAV chunk sizes and OGG page granule positions (Vorbis and Opus, header
arithmetic, no decode); it never reclassifies a cue or alters the manifest. A version 1
manifest upgrades by re-running scan - that one command stamps schema 2 and writes the
per-cue `entries` map; nothing else is required (#247).

`--strict` turns findings into a non-zero exit (an ambiguous cue - the same name resolving
to both roles - or a long-SFX finding), so a CI step fails loudly instead of scrolling a
warning past. `--report <file>` writes the machine-readable scan report (snake_case JSON:
per-cue `cues` with `role`/`classified_by`/`path`, `warnings`, `long_sfx_warnings`,
`ambiguity_count`, `strict_failure`) for CI annotation. The same report is a core type:
code-only consumers call `ScanReport.FromDirectory(root)` (it also carries the scanned
`Library`, so one scan answers the manifest and the findings) with no CLI dependency, and
`ScanReportJson.Serialize` writes the same wire format.

### `duackcli normalize <dir> [<outDir>]`
Measures each WAV track's RMS/peak loudness, reports the loudest track, and (when an output
directory is given) writes gain-normalized WAV copies so every track matches the loudest
track's RMS level. The output carries the input's DUCK role tag (#241); other WAV metadata
(`LIST/INFO` fields beyond the tag, `smpl`/`cue` loop points) is not preserved by the NAudio
rewrite. Aliases: `loudness`, `analyze`, `analyse`, `measure`, `loudnorm`.

### `duackcli tag <file> <track|sfx>` / `duackcli untag <file>`
Writes or removes the DUCK role tag (`AudioRoleTag.FieldName`) in the file's own metadata —
the WAV rides the RIFF LIST/INFO chunk, the OGG the Vorbis comment (carrier picked from the
extension). The tag is the single authoritative classification: a track-tagged WAV sitting in
`SFX/` classifies as a track in the next `scan` without moving or renaming the file. The
WAV edit is a pure chunk rewrite — the `data` chunk survives byte-for-byte; the OGG path
re-serializes the comment through Atl.NET and keeps the audio playable. `spatial` is
reserved (rejected with exit 1), as is any unknown role; untagging an untagged file succeeds
as a no-op. See the `audio-library` skill for the role-tag spec and the tag-first,
directory-fallback precedence.

```
dotnet run --project tools/DuackCli -- tag <app>/Content/Audio/SFX/battle.wav track
```

### `duackcli skill`
Prints this skill text — the agent-facing doc for the installed tool, embedded into the binary
at build time and self-stamped with the Duack version its frontmatter carries. An agent that
finds a `duackcli` binary gets matching docs without the repo, README, or skills.sh.

## Wiring duackcli into a consumer project

Run the tooling before the game build, not after: the web head loads the manifest at
runtime, so a stale manifest means a cue that 404s. Two copyable shapes.

MSBuild pre-build target (the manifest regenerates whenever the audio tree changes; dotnet
build, KNI, and MonoGame heads all pick it up):

```xml
<ItemGroup>
  <AudioRoot Include="$(MSBuildProjectDirectory)/Content/Audio" />
</ItemGroup>
<Target Name="DuackScan" BeforeTargets="Build"
        Inputs="$(MSBuildProjectDirectory)/Content/Audio/**/*"
        Outputs="$(MSBuildProjectDirectory)/Content/Audio/audio-manifest.json">
  <Exec Command="duackcli scan &quot;%(AudioRoot.Identity)&quot;" />
</Target>
```

CI gate (fail the pipeline on a misfiled track; annotate from the report JSON):

```yaml
- name: Audio scan (strict)
  run: |
    dotnet tool install --global DuackCli
    duackcli scan src/Game/Content/Audio --strict --report scan-report.json
- uses: actions/upload-artifact@v5
  if: failure()
  with:
    name: scan-report
    path: scan-report.json
```

Code-only (no CLI, no build target - a build script or a game-side check reads the same
report the CLI prints):

```csharp
var report = ScanReport.FromDirectory(audioRoot);
if (report.StrictFailure)
    throw new InvalidOperationException($"audio scan findings: {report.AmbiguityCount} ambiguous, {report.LongSfxWarnings.Count} long SFX");
```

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

