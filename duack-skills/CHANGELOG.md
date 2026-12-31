# Skills changelog

One line per skill per change, newest first. Each line points at the
main `CHANGELOG.md` entry and the PR that shipped the change; the
details live there, not here. If your copied skill folder is stale,
this file (copied alongside the skills) tells you what changed since
your copy; check [`MIGRATION.md`](MIGRATION.md) for old to new pairs.

Sections are keyed by package preview (`## 0.1.0-preview.6`), never by
the day something changed: a copied skill folder only knows the package
version it stamped, so that is the address it can diff against. New
entries land under `## Unreleased`, which release prep folds into the
new preview's section - the same promotion the main `CHANGELOG.md`
does for `## [Unreleased]`.

## Unreleased

- mix-states - the enum-adapter example moves from the abstract `GameMix` sketch to the dungeon sample's real `DungeonMix { Calm, Combat }` adapter with its driver-constructor startup sync check (`samples/Dungeon/Duack.Sample.Dungeon/MixStateSetup.cs`), and the runnable-example lines name the dungeon's gameplay-driven driver beside the story demos' scripted rides (#336)
- audio-core, crossfade, mix-states - the sample-pins path after the per-sample test split: `tests/Duack.Sample.Tests` is three projects, one per sample core (`tests/Duack.Sample.Dungeon.Tests`, `tests/Duack.Sample.Story.Tests`, `tests/Duack.Sample.Crossfade.Tests`), so the skills' pin-location references name the matching project

## 0.2.0-preview.2

- adapters, crossfade - the fresh-publish staging gotcha (#297): a head's raw-`Copy` build outputs never register in MonoGame's content-manifest staging list, so a fresh checkout publishes a head whose `TitleContainer` reads fail silently into the empty fallback (the dev machine's stale `obj` cache masks it); register the copies (the crossfade `.Web` head's append target is the reference) and verify fresh-clone publishes, never the dev cache
- audio-library, buses, concurrency, ducking, mix-states, playlists, sfx-variation, spatial, track-duration - the package lists and install blocks name `Duack.MonoGame.Web` beside `Duack.KNI` (#297, exp 17); sfx-variation attributes `WebAudioSfxBackend` to both adapters, spatial's see-also says the web adapters' wiring, and track-duration's web capability note splits the element host (duration populates) from the nkast host (BlazorGL duration stays zero)
- adapters, crossfade - the web heads' JS audio layer is one layer (#297, exp 17): `Duack.KNI` ships `AudioElementMediaPlayerHost` + the same `duack-music.js`/`duack-webaudio.js` bridges as `Duack.MonoGame.Web` (the flat `window.DuackWebAudio` is retired - MIGRATION.md carries the rename pair), the adapters skill's KNI package story and wiring example name both hosts, and the crossfade skill's KNI head description shows the element-host construction
- audio-core, crossfade, adapters, player-settings - the MonoGame.Web adapter documented beside KNI (#297, exp 17): the audio-core skill's install/wiring/namespace lists gain `Duack.MonoGame.Web` (`AudioElementMediaPlayerHost` over the `duack-music.js` bridge, `LocalStorageKeyValueStorage` for player settings), the crossfade skill's web-model section names the shipped adapter instead of a future one, the adapters skill gains the web-head command-path gotcha (page-to-game commands ride the game's tick through a pending slot - synchronous `[JSExport]` calls from real Firefox drags raced event delivery and a delayed replay regressed the slider to its pre-drag value), and player-settings names the second storage supplier
- adapters, crossfade - the MonoGame.Web adapter graduates (#297, exp 17): the adapters skill's package list gains `Duack.MonoGame.Web` with the which-web-adapter story (KNI/Blazor -> `Duack.KNI`; MonoGame browser-wasm -> `Duack.MonoGame.Web`, music on the `duack-music.js` bridge behind `AudioElementMediaPlayerHost`, sfx on the shared `window.DuackAudio.sfx` bridge), and the crossfade skill's sample paths follow the naming ruling (`.Web` = MonoGame.Web head, `.KNI` = the KNI/Blazor head, both documented side by side)
- adapters, crossfade, track-duration - the exp 17 web learnings (#324, PR #325): the adapters skill's framework-free web stack story + FAudio silent-failure warning + unlock contract + the JS asset contract (`duack-*.js` files, `window.DuackAudio.<capability>` globals, serving conventions), the crossfade skill's web-model no-overlap property (holds for MonoGame.Web, not just KNI), and the track-duration skill's "no game-side duration probers" rule; evidence on #297
- audio-core, crossfade - `MusicManager` implements `IDisposable`: `Dispose()` detaches the backend's `TrackEnded` and the playlist forwarding so a backend that outlives its manager cannot fire into a dead one (idempotent; playback-driving methods then throw `ObjectDisposedException`), `Next()` starts its transition on the calling frame like `Play`, and the transition readbacks cover a stop fade (#302, PR #310)
- crossfade, mix-states, concurrency, audio-library - the sample paths after per-sample ownership (#268, PR #270): `samples/Crossfade/Duack.Sample.Crossfade(.Desktop/.Web)` and the sample's own core `Duack.Sample.Crossfade` (no shared `Duack.Sample.Core` - the tests pin the story and crossfade cores), the story demos at `samples/Story/Duack.Sample.Story(.Desktop/.Web)` with `MixStateController` in the story core, the concurrency example at `samples/Concurrency/Duack.Sample.Concurrency` owning its own SFX copies, and the web heads' manifest fetched from the build-copied wwwroot (no longer checked in)
- player-settings - the store carries caller-defined values: a nullable `CallerValues` table (`Dictionary<string, JsonElement>`, every JSON shape, no custom converter, the audio pair authoritative, old files a valid subset), and the crossfade seconds clamp widens [0.1, 10] -> [0.1, 30] - real transition windows run past 10 s, and the persisted field must carry the caller's truth (#237, PR #267)
- crossfade - the desktop overlap's outgoing fade: an un-authored fade-out is a 0.2 s fast ease (a dogfood default that contradicted the documented equal-power overlap), so the doc now states the precedence chain and the requirement — author `FadeOutSeconds` on the playlist tracks at the full window to get the documented behavior; the desktop-head paragraph also matches reality (the sample's own focus model drives input, not Gum's Forms registration, and the pad focus draws as a ring; the sample's volume rides the RIGHT stick)
- crossfade - the desktop head beside the web head (`Duack.Sample.Crossfade.Desktop`, the same core over DesktopGL adapters with a Gum Forms UI mirroring the web card; Gum/KernSmith are sample-only, #250), and the stale claim that the sample sits outside `Duack.slnx` corrected with the move
- crossfade - the sample's path after the per-sample layout move: `samples/crossfade/Duack.Sample.Crossfade.Web`, with the engine-free `Duack.Sample.Crossfade.Core` beside it (#248)
- cli, audio-library - the schema 1 -> 2 manifest upgrade guide: re-running `scan` is the whole upgrade (stamps `schema_version: 2`, writes the per-cue `entries` map); v1 keeps loading, so nothing is forced - regenerate when tags enter the authoring flow (#247)

## 0.1.0-preview.9

- cli - `normalize` output WAVs carry the input's DUCK role tag; other WAV metadata (non-tag `LIST/INFO` fields, `smpl`/`cue` loop points) is still not preserved by the rewrite (#241)

## 0.1.0-preview.8

- cli - `scan --strict` (non-zero exit on an ambiguous cue or a long-SFX finding) and `--report` (snake_case ScanReport JSON for CI annotation), plus the build-wiring section: MSBuild pre-build target, strict CI step, and the code-only `ScanReport.FromDirectory` call (#207, PR #219)
- cli - `convert` honors the DUCK role tag: a track-tagged WAV is a song without a playlist entry, and a converted OGG carries the source's role tag in its Vorbis comment (#205, PR #217)
- cli - `skill` command: prints the embedded agent-facing cli skill text, version-stamped for the running tool (#204, PR #212)
- cli - `tag`/`untag` commands: write or remove the DUCK role tag in a WAV's LIST/INFO chunk or an OGG's Vorbis comment, audio bytes preserved, so a file classifies by tag without moving or renaming it (#204, PR #212)
- audio-library - the DUCK role tag section: precedence (tag, playlist, directory), the carriers, `ScanDirectory(root, warnings)` with per-cue `Entries` (role/classified_by/path), physical-path probing for tagged cues, tagged tracks joining auto-playlists, the desktop-scans-live note, and schema 2's additive `entries` with v1 manifests loading unchanged; the normative spec is bundled as the skill's `references/role-tag-spec.md` (#203, #206, PR #211)
- cli - `scan` now also warns about audio in `SFX/` running at least 30 s (`AudioDuration.SfxDurationWarningThreshold`), read from WAV chunk sizes and OGG page granule positions without decoding; the scan section documents the warning and its never-reclassify guarantee (#202, PR #209)

## 0.1.0-preview.7

- crossfade, adapters - browser/WASM UI pitfalls so the next web head meets them without rediscovering them: the web head's game-clock race on slow hosts (variable timestep as the fix) and the Chromium-only interpreted runtime in Debug live in `adapters`, the per-frame UI pitfalls (render batches landing late, interacted inputs keeping their DOM value) in `crossfade`, with the crossfade sample as the working reference (#160, PR #179)
- audio-core - the quick-reference now matches the shipped bus/mix-state model: bus composition includes the state-factor/mute-pause/duck layers, the core-types list names `BusMixer`/`BusView`/`MixStateManager` (and `MusicManager`/`SfxManager` bus surfaces), and the topic list links `buses` and `mix-states` (#154)
- crossfade, sfx-variation, cli, adapters, player-settings, track-duration - corrected stale skill claims (per-call `Play` fade argument is named, `SfxManager.Play` returns true for `MutedZeroGain` and false for priority/backend refusals, `VolumeCurve` is quadratic with no dB floor, `convert` requires `--playlists` or `--all`, WebAudio SFX adapter also exposes voice-control/positional/live-mix surface, track-duration install is core-first) (#154)
- migration - `MIGRATION.md` now shows before/after C# examples for preview.5 -> preview.6 API moves (breaking changes, selected new-in-preview.6 surfaces, and behavior/default changes) so existing consumers can update by example (#154)

## 0.1.0-preview.6

- player-settings, audio-core, config, adapters, mix-states — `ApplyOverrides` preserves the whole
  authored graph (user buses, voice limits, spatial settings, mix states) and overlays only the
  player-tunable values; stale `AudioConfig` schema and document-serialization claims are removed (#150)

- concurrency, spatial — `PlayDetailed`/`LastPlayResult` report `SfxPlayResult.MutedZeroGain` for a
  zero-effective-gain play (still not a refusal; `Play`'s bool stays true and `PlayAt` stays null);
  the spatial skill's "stays `Played`" mute-floor claim is corrected (#72)

- crossfade, player-settings — the default crossfade is 3.5 s so the out-of-the-box blend is
  hearable as an actual crossfade; author a shorter fade explicitly for a snappier switch (#141)

- mix-states — the skill points at the runnable scenario: the story demos on both heads ride a
  shared engine-free `MixStateController` (calm/combat, an eased transition during the battle
  crossfade), pinned headlessly by `Duack.Sample.Tests` (#127)

- playlists — `PlaylistTrack.Repeat` holds just one track in a loop on natural completion
  (the "track intro -> loop" pattern, author it with `.Track(name, context, repeat: true)`);
  `Next()` breaks the loop and the flag is ignored under bag shuffle (#53)

- all skills — entries group by package preview in this changelog (sections were date-keyed when this landed), and `MIGRATION.md` lists each break as a Before / After / issue table row (formatting only; the entries are unchanged, re-copy just for the new shape)

- all skills — the `metadata.duack` stamp names 0.1.0-preview.6 and every skill's frontmatter now
  validates against the Agent Skills spec: `metadata.packages` lists are block-style (the
  validator's strict YAML parser rejects `[...]` flow lists) and the `adapters` description is
  quoted (#119)

- track-duration, audio-core — the legacy float readback (`CurrentTrackElapsedSeconds`/`CurrentTrackDurationSeconds`) is removed; `Position`/`Duration` (TimeSpan) are the one readback, and the skills now teach only that (#107)
- cli — the loudness alias facades and the `LoudnessMeasurement` record are removed from the tool package; the skill's commands and canonical `LoudnessAnalyzer` members are unchanged (#106)
- all skills — every SKILL.md gains a where-this-works line, a per-skill install section, and a `metadata.packages` frontmatter list; the repo gains the `skills.sh.json` discovery contract and the README gains the `npx skills add ultimateownsz/Duack` one-liner (#100)
- all skills — every SKILL.md declares `license: MIT` in its frontmatter, so a copied skill carries its license without the repository's root `LICENSE` file (#100)
- adapters — the wiring examples compile now: `SoundEffectClipLibrary(library)` (not `(content, library)`), `KniMediaPlayerHost` spelling, and the web example wires `WebAudioSfxBackend` instead of claiming music-only (#102)
- player-settings — the overlay flow passes `sfxBusVolume` to `SfxManager`, where the parameter actually lives, not to `MusicManager` (#102)
- sfx-variation — the backends list names `WebAudioSfxBackend` (Duack.KNI) instead of "no SFX backend on web" (#102)

- playlists — the config-embedding example (`AudioConfigBuilder().WithPlaylists(...)`, an API removed with the audio-config.json deprecation) is replaced by the standalone `PlaylistJson` round-trip and the `MusicPlaylistController` wiring (#92)
- all skills — every SKILL.md gains the `metadata.duack` version stamp and this changelog ships with the directory copy (#83)

- mix-states — state targets are a multiplicative factor layer now, not a bus-volume write; `BusView` gains `StateFactor` (#68)
- buses — `BusView` gains the `StateFactor` contribution alongside `DuckRatio` (#68)
- audio-core — readback shapes updated for the state-factor layer (`BusView.StateFactor`) (#68)
- player-settings — slider writes survive an in-flight mix-state transition; both layers compose multiplicatively (#68)

- spatial — new skill, riding the 2D positional APIs (`SetListener`, `PlayAt`, `SfxSpatialVoice`) introduced after 0.1.0-preview.5; its samples need the unreleased package (#34)
- mix-states — new skill, riding the named mix-state APIs (`WithMixState`, `MixStateManager`) introduced after 0.1.0-preview.5; its samples need the unreleased package (#46)

- concurrency — new skill, riding the voice-limit APIs (`WithVoiceLimit`, `WithCueVoiceLimit`) introduced after 0.1.0-preview.5; its samples need the unreleased package (#38)
- buses — the flat bus table is the one storage for every volume; one resolver owns the whole table; `BusView` gains `DuckRatio` (#36)
- config — `AudioConfig.MasterVolume` and the per-section `MasterVolume` properties removed; `SfxConfig.Buses` re-typed to the shared `BusConfig` table (#36)
- audio-core — quick reference updated for the flat bus table and the single resolver (#36)
- ducking — a duck source targeting `sfx` now scales the fixed (un-routed) SFX path too (#36)
- sfx-variation — plain `SfxManager.Play` cues now resolve on the `sfx` bus entry; `ZeroEffectiveGain` reports silent fixed-path plays (#36)
- audio-library, crossfade, playlists, adapters, cli, track-duration — unchanged by the bus-table unification; re-copy only for the version stamp (#36)

- buses — new skill, riding the user-bus APIs (`WithBus`, `BusMixer`, the unified `Views`) introduced after 0.1.0-preview.5; its samples need the unreleased package (#36)
