# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Detailed per-change notes live in [`.opencode/audit-log.md`](.opencode/audit-log.md).

## [Unreleased]
### Added

- **Scan findings are now data: the ScanReport, `scan --strict`, and `scan --report`.** Who
  notices: CI pipelines that should fail on a misfiled track, and code-only consumers (build
  scripts, game-side checks) that need findings without the CLI. `ScanReport.FromDirectory` lands
  in the core - pure BCL, no CLI dependency - carrying each cue's resolved role, deciding source,
  and path, classification warnings, long-SFX findings, and the ambiguity count (a cue resolving
  to both roles); its `Library` property means one scan answers both the manifest and the report.
  `duackcli scan --strict` exits non-zero when the report has an ambiguous cue or a long-SFX
  finding (warnings alone still exit 0; reserved/unknown tag values warn but never fail); the
  manifest still lands on a strict failure. `--report <file>` writes the snake_case JSON
  (`ScanReportJson`) for CI annotation - the same wire format a code-only consumer serializes.
  `AudioDuration` (the header-arithmetic duration reader and the 30 s threshold constant) moved
  from the CLI into the core so the long-SFX finding is reachable without it - additive for core
  consumers, no behavior change in the tool. The cli skill documents `--strict`, `--report`, and a
  build-wiring section: a copyable MSBuild pre-build target, a strict CI step annotating from the
  report, and the code-only call. What to do: nothing until you want the gate; add `--strict` to a
  CI step to fail loudly on misfiled audio. duack-skills: the cli skill ships all of it. (#207)

- **`duackcli convert` honors the DUCK role tag.** Who notices: anyone who tagged a track
  sitting in `SFX/` (or anywhere outside the playlist's reach) and wants it encoded. A
  track-tagged WAV is a song alongside the playlist source - it converts to OGG without a
  playlist entry naming it; an sfx-tagged or untagged WAV keeps the existing behavior exactly
  (`--all` semantics unchanged). The consistency rule lands with it (C6): a converted OGG
  carries its source WAV's role tag in the Vorbis comment, loadable roles only, so the file -
  not just the manifest - stays the classification truth after conversion; a comment-write
  failure warns and never fails the conversion. The `ConversionPlanner`/`SongSet` policy stays
  pure: the tag is read in the CLI and folded into the same `isSong` input the planner always
  took. What to do: nothing - playlists keep working unchanged. duack-skills: the cli skill's
  convert section documents the tag as a song-set source. (#205)

- **`duackcli skill` prints the agent-facing skill text for the installed tool.** Who notices:
  AI agents (and their operators) that find a `duackcli` binary without the repo, README, or
  skills.sh. The cli skill text is embedded into the binary at build time and printed verbatim,
  frontmatter and version stamp included; the printed `duack:` version is pinned to the running
  assembly's version by a test, and the lockstep cli-v tags keep text and binary from the same
  commit. What to do: point your agent at `duackcli skill` output. duack-skills: the cli skill
  documents the command. (#204)

- **`duackcli tag` and `duackcli untag` author the DUCK role tag from the command line.** Who
  notices: anyone who wants a file classified by role without moving or renaming it - the gap the
  tag exists for. `duackcli tag <file> <track|sfx>` writes the tag into the file's own metadata:
  a hand-rolled RIFF `LIST/INFO` rewrite for WAV (audio `data` chunk preserved byte-for-byte,
  written atomically) and Atl.NET's Vorbis comment writer for OGG (role survives save/load
  un-normalized; the file stays playable). `untag` removes the field and succeeds as a no-op on
  an untagged file; reserved (`spatial`) and unknown roles are rejected with exit 1 before
  anything is written. The carrier is picked from the extension. What to do: run it on files
  you want classified by tag - the very next `scan` honors it. duack-skills: the cli skill
  documents the commands. (#204, #206)

- **A scan now classifies by the DUCK role tag, and the manifest records why.** Who notices: anyone
  whose audio file sits in the wrong convention directory, and anyone reading an
  `audio-manifest.json`. `AudioLibrary.ScanDirectory` reads each file's DUCK role tag: a
  track-tagged WAV in `SFX/` classifies as a track (and an sfx-tagged OGG in `Tracks/` as a sound
  effect), wherever the file physically sits; untagged files keep the directory convention
  unchanged. The manifest (schema version 2) gains per-cue `entries` - each cue's resolved
  `role`, what decided it (`classified_by`: `tag` or `directory`), and the file's physical `path` -
  and version 1 manifests keep loading unchanged, so re-running `duackcli scan` picks up roles
  while doing nothing stays valid. The reserved `spatial` value and unknown values warn (never
  fail) and classify by directory; a cue resolving to both roles warns and the first file wins.
  The optional warnings collector (`ScanDirectory(root, warnings)`) is the surface the future scan
  report builds on. What to do: nothing unless you read the manifest - the entries map is additive.
  No duack-skills change: the skills pass lands later in this phase with the desktop note, per
  the plan. (#203)
- **The `DUACK` role tag's vocabulary is published in the core.** Who notices: anyone
  preparing for the role tag before the scan honors it, and third-party tool authors
  implementing the spec. `AudioRole` (Sfx, Track) and `ClassificationSource` (Tag,
  Playlist, Directory) round-trip their snake_case wire strings through the
  source-generated context, unknown values throw at the trust boundary, and a spatial
  role is reserved outside the enum (`AudioRoleTag.SpatialValue`) until a user asks.
  The spec constants ship as one definition - `AudioRoleTag.FieldName` (`DUCK`),
  `ValueOf`/`Parse` - so code-only tag authors reference the library instead of
  hand-typing magic strings. What to do: nothing yet - nothing classifies by tag until
  the scan reads it later in this release. No duack-skills change: the vocabulary alone
  changes no consumer workflow; the skills pass lands with the scan classification.
  (#203, #206)

- **`duackcli scan` now warns about minute-long audio sitting in `SFX/`.** Who notices: anyone
  who drops a music file into the wrong directory - the misfiled song scanned, converted and
  loaded as a sound effect with no signal anywhere. Scan reads each `SFX/` file's duration from
  its own headers (WAV chunk sizes, OGG page granule positions for Vorbis and Opus - no decode)
  and prints one warning line per file at or above 30 s (`AudioDuration.SfxDurationWarningThreshold`,
  a named constant): `warning: SFX/battle.wav runs 3:41 - music usually lives in Tracks/`. What
  to do: nothing - the warning only ever warns; a long ambience loop in `SFX/` is legitimate,
  classification and the manifest are byte-identical with the warning code removed, and files
  whose headers cannot be walked stay silent instead of failing. (#202)

### Changed

- **CA2014 (stackalloc inside a loop) is now a build error, not a warning.** Who notices:
  contributors - the second potential stack overflow in one day (the duration readers, then the
  LIST writer) showed a review-time warning is not catching the pattern. A new `.editorconfig`
  raises CA2014 to `error` for all C# in the repo, so `dotnet build` (and CI) refuses a loop
  that stackallocs its scratch buffer per iteration; the gate was verified by building a
  deliberately violating file and seeing the error fire before the file was removed.
  `AGENTS.md` states the rule: declare the buffer once beside the loop. What to do: nothing -
  the codebase builds clean under the gate. No duack-skills change: nothing a consumer calls
  changed. (no issue - repo hygiene)

### Internal

- **The skills changelog is keyed by package preview, not by date.** Who notices: anyone holding a
  copied skill folder and asking "what changed since my copy" - the folder knows the package version
  it stamped, so the preview is the only address it can diff against, not the day something changed.
  The dated sections in `duack-skills/CHANGELOG.md` are folded into `## 0.1.0-preview.7` and
  `## 0.1.0-preview.6` (entries unchanged); new entries land under `## Unreleased`, which release
  prep promotes into the new preview's section - the same promotion the main changelog gives
  `## [Unreleased]`. `tools/plan_check.py` fails a date-keyed section, and the `changelog-auditor`'s
  remit now includes the skills changelog lines and their preview grouping. What to do: nothing -
  formatting only, the entries are the same. No duack-skills content change: the changelog's own
  structure is the change. (no issue - repo hygiene)

- **Plan-workspace IDs are gone from code comments, and a gate keeps them out.** Who notices:
  contributors and AI agents reading the source without the planning workspace open - a `C7` or
  `D40` in a comment means nothing there. Every plan ID (`C<n>`/`D<n>`) in a `.cs` comment across
  src, tools, samples, and tests now states the rule itself or cites the issue number (issue
  references stay allowed); `tools/plan_check.py` fails the build on a plan ID in a code comment
  (verified red-first with a probe file, and code tokens like `Keys.D1` or a `:D2` format are
  exempt), and `AGENTS.md` states the rule. What to do: nothing - comments only, no behavior
  change. (no issue - repo hygiene)

- **README's CLI section matches the shipped commands.** Who notices: anyone reading the repo
  front page. The command table gains `tag`, `untag`, and `skill` alongside convert/scan/normalize,
  and the "moments automation is faster than typing" bullets name classification-by-tag (the file,
  not the filename) and the skill text that ships with the binary. What to do: nothing. Ships with
  no test because it is a README-only change. (no issue - repo hygiene)

- **CI's first-party GitHub Actions are pinned to their node24-based majors.** Who notices:
  contributors watching the CI logs - the Node.js 20 deprecation warnings on
  `actions/checkout@v4`, `actions/setup-dotnet@v4`, `actions/setup-python@v5`,
  `actions/upload-pages-artifact@v3` and `actions/deploy-pages@v4` are gone. What to do:
  nothing; the bump was verified against each action's migration notes (no workflow here
  uses the triggers checkout v7 restricts, and the Pages site ships no hidden files), and
  no workflow inputs changed. (#215)

- **The scan duration reader no longer stackallocs inside its loops (CA2014).** Who notices:
  no one - behavior is unchanged and the analyzer finding is invisible at runtime. The WAV
  chunk walk and the OGG page walk now read into two loop-invariant scratch buffers
  allocated once per call, instead of carving stack space per iteration that is only
  reclaimed when the method returns; a scan of a hostile content tree (thousands of
  chunks or pages) can no longer grow stack use with the file's structure. What to do:
  nothing; no API or output changed. Pinned by the existing 54 tool tests, which are
  unchanged by the fix.

- **Experiment 11 opens: role-treatment composition.** Who notices: anyone
  asking how a resolved role (track/sfx) interacts with the manager and
  treatment layer (crossfade, buses, ducking) once initiative 08's CLI
  features land. The doc asks the yes/no question - does a track-role cue
  played through the SFX path (or an sfx-role cue through the music path)
  either apply the correct per-role treatment or refuse loudly, rather
  than silently misbehave - with measurable headless criteria (bus writes,
  crossfade scope, duck scaling, loud refusal on wrong-manager plays) and
  a one-afternoon, one-head time box on an exp/ branch. The gap is real
  even after the CLI features land: role drives classification today, but
  treatment is manager-driven, and nothing yet pins that the two compose.
  What to do: nothing; no code or API changed. Ships with no test because
  it is a plan-workspace docs-only change.

- **Phase 03 of initiative 08 pins the `duackcli skill` box.** Who notices:
  consumers' AI assistants that find an installed DuackCli binary without
  knowing the repo. The command prints the agent-facing skill text for the
  installed version, the runtime-discoverability bridge the duack-skills
  catalog cannot provide (catalog, skills.sh publication, and version-stamp
  discipline already exist); lockstep cli-v tags keep the printed skill from
  describing any version other than the tool running it. What to do:
  nothing; no code or API changed - the phase has not started. Ships with
  no test because it is a plan-workspace docs-only change.

- **Changelog entries are now compiled from a shipped-notes ledger in
  the plan docs, with a read-only audit behind the compile.** Who
  notices: anyone reading `AGENTS.md`, the plan templates, or the
  subagent briefs. A plan doc now carries a `## Shipped notes`
  section: one line per ticked checkbox, written in the same commit
  as the tick, in changelog voice and citing the box's issue number,
  or an `internal` marker when the user notices nothing. The
  docs-writer compiles those lines into this changelog at QA, and a
  new `changelog-auditor` subagent then reads the ledger against the
  compiled section - every ticked box accounted for, every entry
  traceable to a ledger line, no invented or duplicated issue
  numbers. Plan and design docs no longer carry changelog sections;
  `tools/plan_check.py` fails one, and fails a ticked box without
  its issue number or its ledger line. What to do: nothing; no code or
  API changed.
  Ships with no test because it is a plan-workspace docs change -
  the mechanical half of the gate rides `tools/plan_check.py`'s own
  test suite.

- **Phase 02 of initiative 08 pins the spec constants box.** Who notices:
  code-only consumers authoring role tags from their own build scripts and
  third-party tool implementers working against the published spec (#206).
  The work list now names publishing the `DUACK` field name and the role
  values as public consts in the core, so authors reference one
  definition instead of hand-typing magic strings. Consumers of the
  package itself need no new constants: `AudioRole`/`ClassificationSource`
  ship in the core, and cue-name lookups stay the existing string +
  userland-constant pattern playlists use. What to do: nothing; no code
  or API changed - the phase has not started. Ships with no test because
  it is a plan-workspace docs-only change.

- **The tag command's authoring scope now covers both carriers.** Who
  notices: anyone reading #204 or the plan's authoring phase. The issue
  body pinned `duackcli tag` to `LIST/INFO` (WAV) while the read path and
  convert's carry both handle OGG - leaving `duackcli tag some.ogg`
  undefined. The box and issue now state both spec (#206) carriers:
  `LIST/INFO` for WAV, Vorbis comment for OGG, picked from the file
  extension, so authoring is symmetric with reading across codecs. What
  to do: nothing; no code or API changed - the phase has not started.
  Ships with no test because it is a plan-workspace docs-only change.

- **Phase 02 of initiative 08 gains the Vorbis comment reader box.** Who
  notices: anyone picking up the plan's classification phase. The work
  list now names the OGG half of the read path: a pure-BCL OGG page walk
  to the comment header (no decode) so a role-tagged OGG in `SFX/`
  classifies by tag exactly like its WAV counterpart. Without the box,
  the plan read tags from WAV only while both convention directories
  accept `.ogg` - a silent, codec-dependent hole in the feature.
  Deliberately still out: OGG duration for the #202 warning heuristic
  (last-page granule read, warning-grade only; Atl.NET in the tools
  covers it if ever needed, per C8) and Opus/FLAC readers (spec-reserved
  carriers, per C7). What to do: nothing; no code or API changed - the
  phase has not started. Ships with no test because it is a
  plan-workspace docs-only change.

- **Phase 02 of initiative 08 pins its MIGRATION.md entry as a box.** Who
  notices: anyone picking up the plan's classification phase or reviewing
  the release it ships in. The box names the entry's full content: a
  "New in <preview> (not a break)" section for the role tag surfaces, a
  "behavior/format changes" bullet for the manifest schema bump (version 1
  manifests keep loading; re-scan picks up roles; doing nothing stays
  valid), and the intro line's preview bump. The file itself is untouched
  until the change is real: MIGRATION.md only ever documents shipped
  upgrade paths, and schema version 2 exists in no package yet. What to
  do: nothing; no code or API changed - the phase has not started. Ships
  with no test because it is a plan-workspace docs-only change.

- **Initiative 08's embedded declaration is renamed `tag` (the `DUACK`
  role tag), dropping `mark`.** Who notices: anyone reading the plan's
  overview and phase docs. The vocabulary-rule test settles it: tagging
  is the audio vocabulary (ID3, Vorbis comments, tag editors), the CLI
  verb is already `duackcli tag`, and two names for one concept is
  cognitive load with no payoff; the two-word spec term "the `DUACK`
  role tag" keeps the precision `mark` was chosen for. Caveat C10
  records the decision, and the `classified_by` wire value becomes
  `tag`. What to do: nothing; no code or API changed - the rename lands
  before the spec (#206) publishes, so no migration is involved. Ships
  with no test because it is a plan-workspace docs-only change.

- **Phase 02 of initiative 08 gains its docs box, with the desktop note.**
  Who notices: anyone picking up the plan's classification phase. The work
  list now names the docs pass: role-based classification and its effect
  on auto-playlists in the audio-library skill's example-first shape,
  including the sentence that desktop scans live and ships no manifest -
  the manifest is the web head's stand-in for the directory walk, not the
  feature itself. What to do: nothing; no code or API changed - the phase
  has not started. Ships with no test because it is a plan-workspace
  docs-only change.

- **Initiative 08 names two documentation gaps as explicit boxes.** Who
  notices: anyone picking up the plan's classification or authoring phases.
  Phase 02 now requires the mark spec (#206) to state the precedence chain
  up front - mark first, playlist next, directory the fallback - as its
  first normative rule, so every consumer meets the tag-first contract
  before any field detail. Phase 03 now requires consumer-project wiring
  docs: a copyable MSBuild pre-build target that runs `duackcli scan`
  before the game build, plus the CI variant gating on the scan report's
  strict-mode exit code. What to do: nothing; no code or API changed -
  the phases have not started. Ships with no test because it is a
  plan-workspace docs-only change.

- **Phase 02 of initiative 08 gains the reserved-value tolerance fixture.**
  Who notices: anyone picking up plan/08-embedded-track-marks'
  classification phase. The work list now names the on-disk test of the
  extension path: a WAV carrying the reserved `DUACK=spatial` value must
  scan without failing, classify by directory exactly as an unmarked
  file, and warn - proving caveat C7's unknown-value rule before the
  spec (#206) promises it to future readers. Deliberately not an example
  preset: preset generation stays in the deferred register's generic
  property model. What to do: nothing; no code or API changed - the
  phase has not started. Ships with no test because it is a
  plan-workspace docs-only change.

- **Phase 02 of initiative 08 gains an explicit first commit: the
  `ClassificationSource` enum-mapping test.** Who notices: anyone picking up
  plan/08-embedded-track-marks' classification phase. The work list now names
  the test-first box: every enum value round-trips through the
  source-generated context's wire strings, unknown wire values are rejected
  (strict at the trust boundary, per Postel's law as qa owns it), and
  `Spatial` stays absent from the enum until a user asks, so the
  reserved-value rule is compiler-enforced. What to do: nothing; no code or
  API changed - the phase has not started. Ships with no test because it is
  a plan-workspace docs-only change.

- **Initiative 08's provenance field is named `classified_by` (was
  `decided_by`).** Who notices: anyone reading
  `plan/08-embedded-track-marks/overview.md` or the scan manifest once
  phase 02 lands. Caveat C10 now records the final name and the rejected
  alternatives: `source` collides with OBS audio-input vocabulary,
  `decided_by` points at the answer without naming the verb, and
  sentence-shaped names like `source_is_classified_by` fail chunking and
  reimport the colliding word. `classified_by` names what the scanner
  performs and pairs with `role` as verb + result. What to do: nothing;
  no code or API changed - the name is committed before the spec (#206)
  publishes, so no migration is involved. Ships with no test because it
  is a plan-workspace docs-only change.

- **Initiative 08's provenance field is named `decided_by`, not `source`.**
  Who notices: anyone reading `plan/08-embedded-track-marks/overview.md` or
  the scan manifest once phase 02 lands. Caveat C10 now records why: OBS
  vocabulary reserves `source` for audio inputs, and the field answers why
  a cue classified as it did, not what feeds the signal chain; the
  snake_case name matches the manifest's existing `schema_version` style.
  What to do: nothing; no code or API changed - the name is committed
  before the spec (#206) publishes, so no migration is involved. Ships
  with no test because it is a plan-workspace docs-only change.

- **Initiative 08's role-field naming is settled with its stated reason.**
  Who notices: anyone reading `plan/08-embedded-track-marks/overview.md` or
  proposing `type`/`category` for the embedded mark's field. Caveat C10 now
  records why `role` stays: `type` collides with file type in the same
  manifest and warnings that speak in extensions, `category` blurs with
  bus/mix-state grouping, and `role` names authored intent - the exact
  distinction the mark exists to make. A real consumer misreading it is the
  incident that reopens the naming per the UX-law mapping's add-on trigger.
  What to do: nothing; no code or API changed. Ships with no test because
  it is a plan-workspace docs-only change.

- **Initiative 08's mark is settled as a symmetric role field.** Who notices:
  anyone reading `plan/08-embedded-track-marks/overview.md` or asking which way
  the embedded tag classifies. The mark carries a role (`DUACK=track`,
  `DUACK=sfx`, with `DUACK=spatial` reserved) instead of a track-only sentinel:
  a marked track classifies as a track anywhere, a marked SFX may sit in
  `Tracks/`, role resolution is a documented precedence chain with provenance
  recorded in the manifest, and the mark becomes a published codec-independent
  spec before the reader lands (#206). What to do: nothing; no code or API
  changed. Ships with no test because it is a plan-workspace docs-only
  change.

- **The typed-audio-assets idea moves from the deferred register into plan
  08-embedded-track-marks, with issues #202-#205.** Who notices: anyone
  reading `plan/plan.md` or asking how to mark a WAV as a music track
  without moving it into `Tracks/`. The initiative holds three phases:
  duration-based scan warnings for minute-long audio sitting in `SFX/`
  (warning only, never classification, #202), the embedded RIFF LIST/INFO
  tag as the single authoritative track mark honored by the core scanner,
  the manifest, and runtime probing (#203), and CLI authoring plus
  convert honoring the mark (#204, #205). The broader generic property
  model (extensible properties, presets, a .Duack container) stays in the
  deferred register with its reopening condition. What to do: nothing;
  no code or API changed. Ships with no test because it is a plan-workspace
  docs-only change.

- **Typed audio assets with authored metadata are registered in the deferred
  register.** Who notices: anyone reading `design/deferred.md` or asking for
  Stride-style asset properties (typed music/SFX/spatial source files,
  filename conventions, embedded metadata, an extensible property surface,
  a generated preset). The idea gets an entry with a concrete reopening
  condition: a real user following the documented setup reporting a source
  file that landed on the wrong surface with no signal, or a real consumer
  asking to author asset properties the CLI or a config builder should
  read. What to do: nothing; no code or API changed. Ships with no test
  because it is a plan-workspace docs-only change.

- **Two codec ideas are registered in the deferred register.** Who notices: anyone
  reading `design/deferred.md`. Opus content for the web head (the extension is
  already a `MediaPlayerMusicBackend` constructor parameter and browsers decode
  Ogg-Opus, but Safari does not and the CLI has no Opus encoder) and a core-owned
  codec-resolution contract for runtime consistency across adapters (blocked from
  the core by the pure-BCL rule until a real cross-head divergence is reported)
  each get an entry with a concrete reopening condition - a real web game with a
  stated browser matrix, or a real game reporting a cue that plays on one head
  but not the other. What to do: nothing; no code or API changed. Ships with no
  test because it is a plan-workspace docs-only change.

- **The README intro now names what Duack handles instead of gesturing at it.**
  Who notices: anyone reading the README before the feature table. The intro
  sentence "the audio work every game eventually needs" required context a
  first-time reader does not have; it now reads "smooth music transitions and
  volume control, plus the rest of the audio work you would otherwise
  hand-roll," the same plain words the #libraries listing uses. What to do:
  nothing; wording only, no API or behavior change. Ships with no test because
  it is a docs-only change touching no code or wire format.

## [0.1.0-preview.7] - 2026-12-16

### Added

- **The crossfade sample is now playable with a gamepad end to end.** Who notices: anyone
  opening the published sample with a controller - any pad button starts the boot screen,
  and the sample then drives a visible highlight with the stick or D-Pad in either
  axis, `A` activating the highlighted control - a track row answers like the
  mouse click on it, so the current track (playing or paused) play/pauses and
  any other row crossfades into it (on the volume slider the stick adjusts the
  level; the D-Pad always moves the highlight, so the slider is never a trap).
  Shortcuts work without moving the highlight: `B` stop, `X` toggle crossfade,
  `Y` play/pause, `LB`/`RB` previous/next crossfade duration, `LT`/`RT`
  previous/next track. The page shows both input maps as two-column tables,
  the boot screen names the pad start,
  a vertical volume slider (master bus volume, applied live) joins the crossfade
  controls, and the keyboard's crossfade key moves from `C` to `X` to match the
  pad. The web host also ships
  the KNI pad-registration workaround proven on the experiment branch (a synthetic
  `gamepadconnected` re-dispatch, removable when the upstream KNI fix lands), registers
  KNI's input factory explicitly, and attempts the audio resume on a pad start. The volume slider no longer fights a mouse drag that follows a pad selection: the page renders it from its own synced copy of the value, not the live game state, so a drag is never written back over. What to do:
  nothing - this is the input standard the sample portfolio's C8/C9 caveats state; Chromium
  still needs one click or keypress for audio when started from a pad (the amber hint covers
  it), while Firefox resumes from the pad alone. (#160)

- **Web samples now show an amber hint and resume audio on the first click or keypress.**
  Who notices: anyone playing a web sample that was started without a click or keypress -
  Chromium's autoplay policy does not count gamepad input as a user-activation gesture, so a
  controller-started run leaves the `AudioContext` suspended and every sound queues silently.
  The shared web host script (`src/Duack.KNI/wwwroot/webaudio-sfx.js`, served by the samples)
  now resumes the context on the first real gesture and keeps a "Click the page or press any
  key to enable audio" hint on screen until the context runs, created by the script itself so
  no sample HTML changes are needed. What to do: nothing for consumers who copied the script
  as-is - re-copy it to pick up the unlock flow; `DuackWebAudio.resumeAudioContext()` and
  `DuackWebAudio.state()` are new diagnostic entry points. Regression tests pin the contract
  (`tests/Duack.Adapters.Tests/WebAudioUnlockHintTests.cs`). (#162)

### Fixed

- **The deployed GitHub Pages site now shows the audio-unlock hint: the Crossfade sample's
  web script is synced with the shared web host.** Who notices: anyone opening the published
  Crossfade sample - the Pages workflow publishes that sample, and its `webaudio-sfx.js` was
  an older copy without the unlock flow added in #175/#176, so the deployed site carried the
  pre-hint script and the hint never appeared on it. The sample is music-only (the old
  script's SFX surface was unused) and the shared script is a superset of the old exports,
  so the swap is behavior-neutral apart from adding the hint and the first-gesture resume.
  What to do: nothing; the drift-guard sync test now covers both samples so a deployed copy
  can never silently miss the shared flow again. (#162)

- **The web audio-unlock hint now shows from page load, not just after the first sound.**
  Who notices: anyone opening a web sample that was started without audio playing yet - the
  hint previously waited for the audio backend to construct, which happens at the start
  click, and that click is itself the gesture that unlocks audio, so the hint appeared for a
  split second and vanished (seen on a GitHub Pages deployment). It now shows whenever the
  page's audio is not yet running, matching the exp-branch behavior it was ported from. What
  to do: nothing; the drift-guard tests pin the new contract. (#175)

- **The volume slider's thumb follows the gamepad's stick adjustment on every browser.**
  The slider is an uncontrolled input: once interacted with, Chromium keeps its own DOM
  value and ignores Blazor's attribute write-back, so a pad's stick adjust moved the
  level (and the percentage label) while the thumb stayed behind - the reported Edge
  slider inaccuracy (Firefox propagated the attribute and masked it). The pad's adjust
  now also sets the slider's DOM value directly through the synchronous interop, like
  the transition meter's widths. What to do: nothing. (#160, PR #179)

- **The crossfade sample's docs no longer describe removed UI.** The README and the game
  class's doc comment still documented a corner indicator (green ramp / red hard cut) that
  no longer exists - the toggle is the "Crossfade enabled" checkbox in the transition
  section - and pointed at the volume slider's old position. Both now match the page, and
  the gotchas this PR met live in the skills where the next web head finds them:
  `duack-skills/adapters` carries the web head's game-clock race and the Chromium-only
  interpreted debug runtime, `duack-skills/crossfade` the per-frame UI pitfalls (render
  batches landing late, interacted inputs keeping their DOM value), with the crossfade
  sample as the working reference. (#160, PR #179)

- **A skip no longer restarts the track it skipped away from.** Symptom: skipping to the next
  track while the outgoing track's natural end landed inside its fade-out restarted that
  outgoing track from its start and dropped the pending one - the skipped-away track played
  again ("it started from the start twice"). Repeat=Track restarts still happen, but only
  outside an in-flight transition: the pending swap already plays the track the skip asked
  for. What to do: nothing. (#160)

- **The transition meter's widths now land during the fade on every browser.** On Edge the
  widths rode Blazor's render pipeline and its batches landed late: the DOM kept its old
  width mid-fade and popped to the end state only after the fade finished, with stale
  batches occasionally overwriting fresh ones (the reported flashing) - Firefox delivered
  the same batches on time and masked the problem. The bar widths are now applied straight
  from the game tick through the synchronous JS interop, inside the tick that computed
  them, so the motion is identical on every browser; the meter's labels still ride the
  render pipeline (throttled to ~30fps). What to do: nothing. (#160)

- **The transition meter no longer fabricates an outgoing bar on a fresh fade-in.** A play
  from a stopped mix runs a fade-in with no outgoing track, but the meter drew a declining
  out bar as if a track were fading out. The bar widths now come from a shared, headlessly
  tested rule (`TransitionMeterDisplay`), which also keeps the outgoing bar at zero whenever
  there is no outgoing track. (#160, PR #179)

- **The transition meter now follows the fade in real time on Chromium browsers (the "wild flicker").**
  Symptom: on Edge the meter raced through the fade (a 4s crossfade compressed into ~0.3-1.1s of
  erratic bursts and finished "late" against the audio), while Firefox was steady. Root cause: the
  Blazor host ticks `Game.Tick()` from `requestAnimationFrame`, and KNI's default fixed timestep
  drains a slow host tick into up to 29 catch-up updates of 16.7ms each - Edge under WASM
  interpretation delivers ticks at ~5fps, so the game's simulated clock ran 8-16x faster than the
  wall clock and `MusicManager`'s fade ran on that inflated clock. The sample's web head now runs
  at variable timestep, which makes exactly one update per tick with the real elapsed time, so
  simulated time always equals real time on every browser. What to do: nothing; no surface changed.
  This head is outside `tests/Duack.Sample.Tests` (which pins the shared `Duack.Sample.Core`), so it
  ships without a headless test; the fix was verified against the browser's console log. (#160)

- **The crossfade meter no longer flickers while a transition runs.** Who notices: anyone
  watching the transition meter during a crossfade or a track load - the meter bars carried
  a CSS `width` transition while the game loop sets their width every animation frame, so
  each frame retargeted a 150ms animation and the bar visibly stuttered through the fade
  instead of following it. The bars now take each frame's width directly, which is already
  smooth at frame rate. What to do: nothing. (#160)

- **A crossfade no longer restarts while the web player is still loading the swapped track.**
  Symptom: on Chromium browsers the platform `<audio>` element reports not-playing while it
  fetches and decodes the src the swap just set - a gap that outlasts the end-detection
  settle window - and the KNI backend read that as the NEW track having ended naturally:
  the playlist advanced, the fade restarted from the top, and the transition meter jumped
  back mid-fade, repeating for as long as the load took (Firefox reports playing through
  the load and was unaffected). The end detection now requires the started track to have
  actually produced sound (at least 2s of played time) before a not-playing report can
  count as a natural end. What to do: nothing; no surface changed. (#160)

- **The audio-core skill's bus quick reference now matches the shipped bus and mix-state
  model.** Who notices: anyone using `duack-skills/audio-core` as the entry-point reference -
  its bus section now states the full gain composition (including the state-factor layer,
  mute/pause, and duck ratio) and points to the `buses` and `mix-states` skills, and the core
  types list names `BusMixer`/`BusView`/`MixStateManager` and the manager bus surfaces. What to
  do: re-copy `duack-skills/audio-core/SKILL.md` if you rely on it for bus or mix-state wiring.
  (#154)

- **Several skill examples and contracts now match the code.** Who notices: anyone copying
  `crossfade`, `sfx-variation`, `cli`, `adapters`, `player-settings`, `track-duration`, or
  `audio-core` - the crossfade skill passes the per-call fade by name (not as a positional
  `startIndex`), `SfxManager.Play` is documented as returning true for `MutedZeroGain` and false
  for unknown/priority/backend refusals, `VolumeCurve` is described as the quadratic curve it
  actually is (no decibel floor), `duackcli convert` states that `--playlists` or `--all` is
  required, the web SFX adapter names `WarmHttpCache` and its voice-control/positional/live-mix
  support, and track-duration install is core-first. What to do: re-copy the affected skills. (#154)

- **The skills migration guide now shows real before/after C# examples for the
  0.1.0-preview.5 -> 0.1.0-preview.6 API moves.** Who notices: anyone upgrading an existing
  preview.5 integration - `duack-skills/MIGRATION.md` shows the moved shapes (TimeSpan
  position/duration and the `IMusicBackend` surface, the flat bus table, and canonical
  `LoudnessAnalyzer` members), separates APIs that are new in preview.6 (bus runtime/mix
  states/spatial/voice limits), and notes behavior/default changes (player-settings overlay,
  crossfade default). What to do: use the guide when updating existing code; it is a migration
  record, not a compatibility promise. (#154)

### Internal

- **The README now leads with the samples section and shows the Crossfade sample
  as a screenshot.** Who notices: anyone reading the README. The samples table
  moved directly under the opening paragraph, gained a screenshot column, and
  lists only the Crossfade sample with its deployed live-demo link; the
  Concurrency sample is left out until its planned refactor replaces it. What
  to do: nothing; the deployed demos are unchanged. Ships with no test because
  it is a docs-only change touching no code or wire format.
- **A two-worlds beatmatch puzzle sample is registered as design experiment 10
  (#191).** Who notices: anyone reading the design docs. The experiment asks
  whether live mix state can drive gameplay on both heads - crossfade-gated
  platform solidity, duck pulls on the fade, and a beatmatch riddle - with no
  new engine surface; the pre-authored pitch-variant path counts as a pass.
  What to do: nothing; the doc records the criteria and the effort time box.
  Ships with no test because it is a docs-only change touching no code or wire
  format.
- **The README feature table lists voice limiting, 2D positional SFX, named mix
  states, and track duration/position.** Who notices: anyone comparing Duack's
  feature surface. All four shipped with their own duack-skills guides but had
  no feature-table row, so a reader scanning the README could not tell they
  exist. What to do: nothing; each row names the public members it describes
  and was written from the code, not the request that produced it. No
  duack-skills change: the guides already exist, only the README lagged. Ships
  with no test because it is a docs-only change touching no code or wire
  format.

- **The README carries a "Keep Android Open" badge linking to keepandroidopen.org.** Who
  notices: anyone reading the README - the campaign's own banner is a `<script>` tag, which
  GitHub's Markdown sanitizer strips, so the badge is the static shields.io form of it.
  What to do: nothing; it links out only. Ships with no test because it is a docs-only
  change touching no code or wire format.

- **XML doc drift now fails the build.** Who notices: contributors - a signature change that
  orphans a `<param>`, `<typeparam>`, or cref in a doc-generating project (`src/Duack`, both
  adapters, `tools/DuackCli`) now breaks the build (CS1572/CS1573/CS1574 promoted to errors via
  `Directory.Build.props`) instead of leaving a stale doc behind as a warning; the docs were
  contract-bound anyway, so the build now stops ignoring the moment they disagree with the API.
  What to do: nothing for consumers; missing-doc coverage (CS1591) stays a review-gated warning
  owned by the `api-reviewer` XML doc audit, so the errors fire only on drift, not absence. No
  test ships with this change: a build-config change has no unit-test surface, and its gate is
  the CI build itself, which is the trial's point - it rides a breaking-change diff to be
  judged under CI before landing on its own. (#167)

- **New orchestrator tool `tools/agent_timeline.py` prints a stuck-agent timeline.** Who
  notices: review and orchestration sessions - when a sub-agent runs long, the watchdog runs
  the tool on the agent's transcript instead of reading it, getting one line per tool call
  with elapsed minutes and the gap since the previous call, so a long gap (a hung command,
  an endless loop) shows what the agent waited on. Non-dict and non-tool-use transcript
  lines are skipped instead of crashing the read. What to do: nothing.

- **The Blazor web samples' `Microsoft.AspNetCore.Components.WebAssembly` packages are
  bumped from 10.0.11 to 10.0.16**, matching the December 2026 ASP.NET Core servicing
  release (CVE-2026-136568 hardening). Who notices: contributors - the samples now build
  against the patched components; consumers of the Duack library itself are unaffected, as
  `src/Duack` is pure BCL. What to do: nothing. (#174)

- **Behavior changes now review the docs above them.** Who notices: contributors and review
  agents - `qa` and `api-reviewer` gained a doc-drift lens: a behavior change in a method body
  is a diff to the `<summary>`/`<remarks>` above it even when no doc line moves, an unchanged
  doc that misdescribes the new behavior is a finding ("the change did not touch its doc" is
  the finding, not an exclusion), and a doc stating a checkable claim ("blocks while paused")
  needs a test pinning it or the claim goes - a claimed pin that does not exist is blocking,
  which is exactly what the motivating audit found (`WebPlayerSettingsStore.cs` citing a
  `SettingsDiagnosticsVisibilityTests` that no repo grep can find). What to do: nothing for
  consumers; signature drift already fails the build (#167), and this lens covers the
  prose-vs-behavior drift nothing mechanical can compare, extending the #169 review gates.
  (#170)

- **Three review gates from the skill evaluation are now encoded in the agent briefs.**
  Who notices: contributors and review agents - `qa` now accepts an untested diff only when
  the change had no cheap local test target (unclear, expensive, or integration-heavy path),
  recorded in the changelog like any other skip; `api-reviewer` now demands a proven blast
  radius on public-surface diffs (name the one or two facts safety depends on, prove each by
  running code, cite the run in the verdict - listing callers is the entry gate, not the
  audit); and `docs-writer` applies a layered writing standard to published prose (Diataxis
  placement, Google developer-docs sentences, STE imperative steps, Global English syntax),
  while the changelog keeps its own entry contract. What to do: nothing for consumers; the
  three clauses adopt the `tdd`, `blast-radius`, and `technical-writing` skills' gates into
  the briefs that enforce them, companion to #167 and #168. (#169)

- **The docs-writer brief now enforces why-only comments.** Who notices: contributors and
  review agents - the `.opencode/agents/docs-writer` brief's rules now say a `//` comment that
  restates what the code does (behavior, ordering, units, null constraints) duplicates the XML
  doc contract and the tests, so it is deleted or routed to a test pinning the claim, and a
  reviewer follows the code, never the comment; a comment survives only by naming something
  the code cannot express (an upstream workaround and its version, a magic number's provenance,
  a deliberately unidiomatic shape and the constraint forcing it), and when that why can be
  encoded instead (test, named constant, commit footer) it is encoded and the comment deleted.
  What to do: nothing for consumers; the rule is procedural because no lint distinguishes a
  stale comment from a true one, and the mechanical half of the pair (XML doc drift as a build
  error) rides #167. (#168)

- **GitHub Release bodies now use stable, readable sections instead of one heading per
  commit scope.** Who notices: anyone reading a release - the body previously split into
  roughly two dozen headings (`Music`, `Buses`, `Ci`, ...) and now reads `Features`,
  `Adapters`, `Samples`, `Docs`, `CI/CD`, `General`, with `Sample`/`Samples` combined and
  Web/WebAudio under `Adapters`. What to do: nothing; de-duplication is unchanged, and
  no-scope `feat` commits render under `Features` while no-scope `ci`/`build` commits render
  under `CI/CD`. (#152)

- **The versioning scheme is now written down: Duack stays on 0.x while in preview, the
  preview suffix increments per release, and a breaking API change bumps the minor
  (`0.2.0-preview.1`).** Who notices: consumers deciding when to upgrade - under 0.x a
  minor bump is the ecosystem's understood "this stream may break you" signal, so the
  number itself now carries the warning the changelog entry states, and each breaking
  wave gets a version to hang its migration guide on. `1.0.0` is not planned and carries
  no date: it becomes a decision when real usage exists and the API has held unchanged
  across releases. What to do: nothing; the practice is unchanged (preview.1 through .6
  all shipped under 0.1.0) - the rule now lives in CONTRIBUTING.md's "Versioning"
  section. Ships with no test because it is a docs-only change touching no code or wire
  format. (PR #194)

- **A duplicate category heading in the changelog's Unreleased section now fails the
  docs check.** Who notices: contributors and documenting agents - `tools/plan_check.py`
  (the gate `docs-check.yml` runs) fails on a second `### Added`/`### Fixed`/... heading
  in `[Unreleased]`, the drift that had three `Fixed`, two `Added` and two `Internal`
  blocks accumulate here before the consolidation. Released sections written before the
  convention keep their historical shape, and a promoted Unreleased copies the clean
  section verbatim, so the gate sits exactly where entries accumulate. The `docs-writer`
  brief and the style guide's changelog contract now state the rule the brief left
  ambiguous: a category heading appears once per version section; find the existing
  heading - it may sit further down than where you are looking - and append to it. The
  gate skips fenced code blocks, the heading-in-a-fence class `tools/plan_split.py` once
  had (#22), and the `qa` brief's changelog-coverage lens now matches the contract (one
  heading per category, no date subheadings) where it still said "dated subsection". What
  to do: nothing; append entries to the existing heading. Ships with unit tests for the
  gate (duplicate flagged, distinct categories, grandfathered released sections, and
  fenced headings ignored).
  (PR #196)

- **The style guide moved from `docs/` to `.opencode/style-guide.md`, next to the agent
  briefs that enforce it.** Who notices: contributors and review agents - the guide is the
  working contract (the UX laws no other rule owns and the changelog entry contract),
  cited by AGENTS.md and the briefs, while everything else in `docs/` is consumer-facing
  published documentation; the move puts it beside the briefs that cite it. References
  across AGENTS.md, the docs-writer brief, the design docs and the plan records now point
  at the new path, and `tools/plan_check.py` validates `.opencode/` backticked paths like
  it validated `docs/` ones. What to do: update any saved pointer to
  `docs/style-guide.md`. Ships with no test beyond the plan check's path validation
  because it is a file move touching no code or wire format. (PR #196)

- **Skills prep is now gated instead of remembered.** Who notices: contributors and the
  maintainer releasing a preview - two mechanical gates remove the "did anyone check the
  skills?" step. The release workflow (`release.yml`) fails the release when a skill's
  `metadata.duack` stamp does not match the tag, or when the release carries a "What
  breaks for consumers" entry without a matching `duack-skills/MIGRATION.md` section
  (`tools/update_skill_versions.py --check`; the restamp itself stays a manual release-prep
  step after the samples are re-verified, because the stamp means "verified"). On pull
  requests, `tools/plan_check.py` (which `docs-check.yml` runs with full history now)
  fails a diff that changes public API in `src/` without touching `duack-skills/` - the
  escape is the docs-writer contract's own, stated in the changelog entry
  (`no duack-skills change: <why>`) - and a changed skill with no line in the skills
  changelog's Unreleased block, the gap the #184-era crossfade/adapters additions had.
  A stamp-only restamp needs no naming line: the gate strips version tokens from the
  changed lines and requires the two sides to match, so a release-prep restamp of all
  15 skills never false-fails while any content change alongside a stamp still does.
  What to do: nothing for consumers; restamp in release prep as before, and let a skill
  diff or the stated escape ride any public-API PR. Ships with unit tests for both gates
  (stale stamp, missing MIGRATION section, unnamed changed skill, public-API diff without
  skills touch, stamp-only exemption, and their passing counterparts).
  (PR #197)

## [0.1.0-preview.6] - 2026-12-04

### Added

- **`PlayDetailed` now says `MutedZeroGain` for a play that composed to zero gain.** Who
  notices: anyone reading `PlayDetailed`/`LastPlayResult` diagnostically - previously a play
  muted by a bus, a silence duck, or the positional mute floor read as `Played`, so the
  detailed API said "played" for a cue that never reached a backend, while the
  `ZeroEffectiveGain` event told the truth. What to do: nothing - `SfxPlayResult.MutedZeroGain`
  is a new enum member, the zero-gain contract is unchanged (the event fires, the backend stays
  untouched, no limiter slot, no duck), and `Play`'s bool still returns true for it, matching
  its documented contract; switch on the new member only if you want the distinction. `PlayAt`
  still returns null. (#72)

- **The story demos now play a full named-mix-state scenario on both heads.** Who notices: anyone
  running `samples/Duack.Sample.Desktop` or `samples/Duack.Sample.Web` - the field scenes hold the
  authored "calm" state, and entering the battle eases into "combat" while the battle-music
  crossfade plays, the exact calm-field-vs-combat-area pattern the mix-state acceptance called
  for. What to do: nothing to install - the states are authored in the shared demo mix
  (`SampleAudio.BuildConfig`) and driven by the new engine-free `MixStateController`
  (`samples/Duack.Sample.Core`), so both heads provably play the same mix, pinned headlessly by
  `Duack.Sample.Tests`. The demos' own timings are listenable windows, not the library's
  defaults: the crossfade is 3.5 s and the combat ease 6 s, because the acceptance is judged by
  ear and a 1.2 s fade is over before a listener can point at it; consumers author their own
  value either way (the library default is a separate follow-up). Games copy the same shape: author the states with
  `AudioConfigBuilder.WithMixState`, drive `MixStateManager.ApplyState`/`TransitionTo` from the
  scene changes, and tick `Update(dt)` once per frame. (#127)

- **A playlist can now hold one track in a loop - the "track intro -> loop" pattern the
  README advertises is finally authorable.** Who notices: anyone sequencing a track into
  itself (a battle intro into its loop) - previously `Repeat.Track` looped the first track
  (the intro replayed, the loop never played), `Off` played the loop once and stopped, and
  `Playlist` replayed the intro every cycle, so the pattern needed two playlists and a
  manual switch. What to do: set the new `PlaylistTrack.Repeat` flag (or
  `PlaylistConfigBuilder.Track(..., repeat: true)`) on the track that should hold - tracks
  play in order, then the flagged track loops on natural completion regardless of the
  playlist-level mode; `Next()` breaks the loop (a skip moves on, stopping at the playlist
  end under `Repeat.Off`), and the flag is ignored while a bag shuffle draws order. The
  flag round-trips the source-generated `PlaylistJson` context (`repeat: true` per track
  in hand-edited files), so the web (browser) head and standalone playlist files carry it
  with no converters. (#53)

### Changed

- **The default crossfade is now 3.5 s (was 1.2 s), so the out-of-the-box blend is hearable as an
  actual crossfade.** Who notices: anyone playing a track switch without authoring a crossfade -
  at 1.2 s the blend read as a smeared cut a listener could not judge (maintainer listening,
  #127's demo work); at 3.5 s the blend is hearable. What to do: nothing if you author your own
  value (`AudioConfigBuilder.WithCrossfadeSeconds(...)`, per-playlist track fades, or the player
  settings) - only the out-of-the-box feel changes; games wanting the snappier 1.2 s blend author
  it explicitly. (#141)

### Fixed

- **Player settings now preserve the whole authored config.** Symptom: once a player had saved
  settings, `PlayerSettings.ApplyOverrides` rebuilt `AudioConfig` from a hardcoded subset, so user
  buses (`AudioConfigBuilder.WithBus`), `Sfx.VoiceLimits`, and `Sfx.Spatial` disappeared; a game
  with a custom bus, voice cap, or positional setup lost it as soon as the player moved a slider.
  Who notices: anyone layering player settings over user buses, voice limits, or 2D spatial SFX.
  What to do: nothing - the overlay now clones the authored graph, overlays only the
  player-tunable master/music/SFX volumes and crossfade (adding the standard buses when a
  hand-composed table omitted them), and sanitizes the result; the authored object stays
  untouched.
  Pinned by `ApplyOverrides_preserves_user_buses_and_authored_sfx_configuration` and
  `ApplyOverrides_adds_missing_standard_buses_instead_of_throwing`. The `player-settings`,
  `audio-core`, `config`, `adapters`, and `mix-states` skills are corrected in the same change
  (preservation claims and references to the removed `AudioConfigJson` document serialization),
  and the schema-version reset now names its first-version constant instead of repeating `1`. (#150)

- **The same-track restart comment in `MusicManager` names every cause now.** Symptom: the
  `OnBackendTrackEnded` comment credited only `Repeat=Track` (or a single-track loop) as the
  case where the playlist keeps the same track and the director restarts playback itself, so a
  reader tracing the new per-track `PlaylistTrack.Repeat` loop through that path found a comment
  that did not mention it. Fix: the comment lists all three same-track causes. Docs-only; no
  behavior change. (#53)

- **`MusicManager.Play`'s IntelliSense is one coherent doc block again.** Symptom: the XML doc
  still carried the stacked structure the #110 fix was meant to remove — an older one-line
  summary ("starts the playlist from the top"), then a stray `fadeInSeconds` `<param>` tag, then
  the newer resume summary followed by all four `<param>` tags, with `fadeInSeconds` present
  twice — so the doc build warned CS1571 (duplicate param tag) on every target framework and
  IntelliSense readers saw the mangled summary again. Fix: the resume summary stays (it covers
  the from-the-top default), one `<param>` per parameter. Docs-only; no behavior change. (#123)
- **The README's web (KNI/WASM) getting-started snippet now compiles.** Symptom: the example
  constructed `MusicManager` with the master volume as a fourth positional argument, which the
  compiler routes to the `Random? random` parameter (`float` does not convert to `Random`) —
  CS1503 for anyone copying the web wiring verbatim; the desktop snippet above it already used
  the named `masterVolume:` form, as do all the samples. Fix: the snippet passes
  `masterVolume:` by name, matching the desktop example and the real web sample. Docs-only;
  no library behavior change. (#117)
- **The README's `sfx.Play(cue, duck: true)` example is pinned by a test.** The suite covered
  the default play and the explicit `duck: false` skip, but never the named-argument call the
  README shows. The new test plays with `duck: true` and pins the 0.3x dip of the default
  `sfx` duck source, exactly as the example's comment claims. Test-only; no library behavior
  change. (#117)
- **The core's XML doc builds are now warning-clean: the last cref/paramref drift is fixed.**
  Symptom: the doc build warned CS1584/CS1658 on `BusMixer.SetMute`'s doc (a
  cref spelled with argument names, `SetMute(name, false)`, where the compiler needs parameter
  types), CS0419 on five crefs that point at overloaded methods without naming the overload
  (`Play` three times on `MusicPlaylistController` and once from `PlaylistConfig`, plus `Advance`
  on the music transition sequencer), CS1574 on `SoundEffectSfxBackend`'s doc (a `<see>` to
  `SoundEffectClipLibrary`, which lives in the MonoGame adapter the core assembly cannot see),
  and CS1734 on the `WebPlayerSettingsStore.DefaultKey` const (a `paramref` naming the
  constructor's `key` parameter — a const has no parameters). Who notices: IntelliSense readers,
  who saw warnings in the build log and reference links that could not resolve. Fix: valid,
  disambiguated crefs, and plain text where the target lives in another assembly or is not a
  parameter. Docs-only; no behavior change. (#114)
- **The crossfade sample's page did not compile after the float-readback removal.** Symptom:
  building the sample locally fails with CS1061 — `Index.razor` still called the removed
  `Game1.CurrentTrackElapsedSeconds` (the #107 sweep covered `.cs` and `.md` but never
  `.razor`), and CI never saw it because the crossfade and web samples are not in
  `Duack.slnx`, so the solution build skips their pages. Fix: the page reads
  `game.Position` (`Game1` gains the `Position` readback beside `Duration`) and the sample
  is now in the solution so CI compiles its razor pages. The sample-gap lesson is recorded
  in `design/TODOS.md`. (#115)
- **`MusicManager.Play`'s IntelliSense showed a half-finished contract.** Symptom: the XML doc
  comment carried two stacked `<summary>` blocks (an older one-name summary, then the resume
  variant's), so the compiler warned CS1573 that `startIndex` and `startPosition` had no
  `<param>` tags and NuGet consumers saw a mangled summary. Fix: one coherent doc block with
  the resume summary and all four `<param>` tags. Docs-only; no behavior change. (#110)
- **The crossfade sample's transition meter no longer stutters on the browser head.** Symptom:
  during a crossfade (and a fresh fade-in from the beginning) the meter bar visibly froze-then-
  jumped on Firefox, with nothing in the console. Cause: the razor UI re-renders every
  animation frame, and each frame's width update restarted the bar's 50 ms CSS transition
  faster than it could complete — on Firefox's uneven WASM render cadence the bar's animation
  never got to run. Fix: the meter bars' CSS transition is widened to 150 ms, so it rides out
  render bursts as a low-pass (the bar moves a fraction toward each new width instead of
  restarting); the transition clock itself is time-correct and untouched. The fix was verified in Firefox by the reporter. Sample CSS only; no library change.
  The half of the behavior that IS observable headless is pinned by tests
  (`TransitionClockTests`): on the sequenced (web) path the meter's clock —
  `MusicManager.TransitionElapsedSeconds` — is monotonic, advances by at most one frame's
  delta per tick (no jump can move the bar more than the frame it belongs to), is continuous
  across the fade-out to fade-in boundary, and the ratio the meter renders never goes
  backwards. The red run also documented the reporting contract: the frame that completes a
  transition flips `IsTransitioning`, so the meter's last live sample is one frame short of
  the full duration — the tests pin that too. (#112)
- **Three skills showed wiring that does not compile or predates the web SFX backend.**
  Symptom: a consumer following the `adapters` skill's desktop example would write
  `new SoundEffectClipLibrary(content, library)` (the constructor takes only the library) and
  `new KnMediaPlayerHost()` (the class is `KniMediaPlayerHost`); its web example still claimed
  "no SFX backend on web (music-only)", as does the `sfx-variation` skill's backends list, while
  `WebAudioSfxBackend` ships and the web sample uses it; and the `player-settings` skill passed
  `sfxBusVolume:` to `MusicManager`, which has no such parameter (it is an `SfxManager`
  argument). Fix: the snippets now match the real constructors and the shipped web SFX backend,
  validated against the desktop and web samples' wiring at HEAD. Docs-only; no library
  behavior change. (#102)

### Internal

- **The sprite-loading spike came back green.** A maintainer browser run
  decoded a raw sprite PNG on the web head via `Texture2D.FromStream`
  (evidence on #157), so the experiment verdict is Adopted and the
  portfolio's no-pipeline loading recipe stands on run evidence; the
  same run parsed a hand-authored `.achj` through the MIT
  `FlatRedBall.AnimationChain.Common` package (#158) and a generated
  BMFont atlas (#161), whose boxes keep their real-asset remainders.
  Plan-workspace only; no library behavior change.

- **The preview.6 GitHub Release lists each change once, with scopes spelled the repo's way.**
  Who notices: anyone reading the release body - 17 changes were listed twice: 16 appeared as a
  bare copy plus a copy carrying the `(#123)` reference (a merge commit whose own subject was
  conventional rendered alongside the branch commit it merged), and one was repeated verbatim.
  Scopes also rendered as `### Ci`, `### Net8`, `### Webaudio`, `### Mono game`. What to do:
  nothing; the workflow now runs `tools/normalize_release_notes.py` (stdlib, no dependencies)
  between git-cliff and the notes guard, which drops the reference-less twin in favour of the
  referenced bullet, collapses exact repeats within a section, and maps those four scopes to
  `CI`, `.NET 8`, `WebAudio`, `MonoGame`. Pinned by
  `tools/tests/test_normalize_release_notes.py`; the one-line workflow invocation has no test of
  its own, like the rest of the release shell. (#148)

- **GitHub Releases now get one release's notes, with a heading, date, compare link, and
  scope-grouped sections.** Who notices: maintainers reading the preview.6 GitHub Release;
  previously the workflow ran `git-cliff` with no range, so even with the
  `v0.1.0-preview.4` and `v0.1.0-preview.5` baseline tags present it concatenated every release
  in project history and opened straight at `### Added`. What to
  do: nothing - `CHANGELOG.md` stays hand-written and promoted by the workflow; only the
  generated GitHub Release body changes. The workflow now fetches full history and tags,
  renders the tagged delta with `## [<version>] - <date>` and a
  `compare/v<previous>...v<current>` link, and groups bullets by scope, then changelog
  category (`ci`/`build` land under Internal, `perf`/`style` under Changed, so no
  pseudo-category leaks). It uses the explicit `<previous>..<tag>` range rather than
  `--latest`, which would render a newer tag's notes if a run is overtaken by a later release.
  The step fails when the rendered body holds more than one version heading, and the
  previous-tag lookup accepts any `v<major>` tag, including a future `v10`.
  git-cliff installs through `taiki-e/install-action` instead of a minutes-long `cargo install`.
  Workflow and template only, so no test ships for the workflow itself; the scripts it calls
  are pinned under `tools/tests/`. (#144, #145)

- **`Directory.Build.props` now names `0.1.0-preview.6`, ahead of the tag.** Who notices: anyone
  packing from master - the packed version and the tag check cannot pass against the
  already-published preview.5. What to do: nothing; tag `v0.1.0-preview.6` after this lands. The
  bump lands ahead of the tag so the tagged commit carries the shipping version, `AGENTS.md`
  names both that path and `release.ps1`'s step 3, and `release.ps1` tags HEAD when the version
  is already set. (#144)

- **The two changelog promotions now run independently.** Who notices: skill consumers whose
  copied folder should carry a dated section after a release, and maintainers reading the
  skills changelog - previously a missing main `[Unreleased]` section also skipped the skills
  date, and a missing skills file failed the release job. What to do: nothing. Promotion moved
  into `tools/promote_changelog.py` (tested by `tools/tests/test_promote_changelog.py`), each
  changelog has its own workflow step, a missing skills file is tolerated, and re-running a
  release (a workflow retry, or a second date on an already-promoted file) is a no-op instead
  of inserting a duplicate or empty section. (#144)

- **`release.ps1` tags HEAD when the version is already set and accepts `### Internal`.** Who
  notices: maintainers running the local build/test/tag/push helper after the version bump
  landed separately - previously it always required an empty bump commit, and a `[Unreleased]`
  whose only category was `### Internal` exited 1 as uncategorized. What to do: nothing; the
  helper skips the empty commit, still tags the versioned commit, and accepts `### Internal`.
  The helper has no automated test because it shells out to `dotnet` and `git`. (#144)

- **A lost previous release tag now fails the release-notes guard instead of publishing the
  whole history.** Who notices: maintainers cutting a release - `tools/check_release_notes.py`
  requires exactly one version heading, a heading that names the released tag, and the
  `[Compare prev...tag]` link, so a clone missing the previous `v*` tag is refused instead of
  rendering every commit under one heading with no compare link. What to do: nothing for a
  normal tag push; if a release tag went missing, restore it rather than re-tagging from
  scratch (a genuine first release would run the check by hand with `--first-release`). Pinned
  by `tools/tests/test_check_release_notes.py`. (#146)

- **Release notes are now rendered and validated before anything is published.** Who notices:
  maintainers - the notes step used to run after the NuGet push and the changelog promotions,
  so a guard failure left the tag and packages published without a GitHub Release. What to do:
  nothing; the date is exported once, the notes are checked, and only then do the NuGet push,
  the promotions, and the GitHub Release run. (#146)

- **Changelog promotion preserves the file's own line endings.** Who notices: maintainers
  running `tools/promote_changelog.py` by hand - it rewrote the whole file with the platform's
  newline, so an LF `CHANGELOG.md` came back CRLF on Windows and a CRLF one came back LF on
  Linux. What to do: nothing; an LF changelog stays LF and a CRLF one stays CRLF, pinned by a
  file-level test in `tools/tests/test_promote_changelog.py`. (#146)

- **Changelog promotion rejects a malformed release date.** Who notices: anyone invoking
  `tools/promote_changelog.py` with `--date` - empty, malformed, and impossible dates were
  accepted and written into the release heading. What to do: nothing; `--date` now requires a
  real `YYYY-MM-DD` and fails with exit 2 before touching the file, pinned by
  `tools/tests/test_promote_changelog.py`. (#146)

- **`release.ps1` now accepts `### Known Limitations` as a changelog category.** Who notices:
  maintainers whose `[Unreleased]` section holds only that category - the helper reported "no
  categorized entries" and exited 1 even though `AGENTS.md` and `CHANGELOG.md` use it. What to
  do: nothing. The helper still has no automated test because it shells out to `dotnet` and
  `git`; only the accepted category list changed. (#146)

- **The plan workspace gains the sample-portfolio initiative.** The
  shipped features get the runnable-game face they were missing: five
  dungeon-themed samples (a branching-story crossfade vignette, a
  settings-and-buses Breakout, a ducking/spatial stealth room, a
  world-swap crossfade puzzle, a voice-limit hoarde arena replacing the
  button-only concurrency sample), each owning one feature topic, MonoGame
  desktop and KNI web heads, engine-free cores with headless gameplay
  pins, CC0-only committed art, maintainer-authored dungeon audio. Its
  first phase is the prerequisite spike both heads depend on - proving a
  web head decodes raw sprite PNGs and pinning the AnimationEditor wire
  format (#156, spikes #157 and #158). Its cross-cutting caveats also
  pin what the reviews found before any sample code exists: all ducks
  stay music-targeted, and persisted settings stay the
  master/music/sfx pair (ambience/ui bus sliders are runtime writes).
  The games are playable by keyboard or game controller on both heads,
  and a sample is deleted only after its tested replacement salvages
  the code the portfolio still needs. Plan-workspace only; no library
  behavior change.

- **The plan workspace matches reality again after the per-track repeat flag merged.**
  The initiative's row moved to Landed with its epilogue, gap table, and pinned-metric record
  filled in; the voice-concurrency phase regained the acceptance checkbox it lost in the
  earlier plan-doc reorganization, now naming #72; and the three phases with
  open acceptance remainders (#72 human listening and browser check, #44 sample held for the
  next NuGet release, #127 two-backend sample plus listening) moved from Landed to Blocked rows
  naming their blockers, so the index stops claiming acceptance that has not happened.
  Plan-workspace only; no library behavior change.

- **The skills' version-stamp refresh gets a tested tool.**
  `tools/update_skill_versions.py` rewrites the "verified against" stamp
  (the `metadata.duack` frontmatter field plus both prose variants) in every
  `duack-skills/*/SKILL.md` to a given full-semver version, preview suffixes
  included. It warns when `MIGRATION.md` has no section for the target version,
  fails loudly when an old stamp survives the rewrite, is idempotent on re-run,
  and supports `--dry-run`. A run rewrites every skill in memory before it
  writes any file — a failing run touches nothing — and each file keeps its
  existing line endings. Behavior is pinned test-first by
  `tools/tests/test_update_skill_versions.py`. It is manual post-verification
  bookkeeping, run only after the samples are re-verified against the target
  version, and it stays out of the release flow: `release.ps1` keeps owning the
  package version, and the stamps are never rewound to the released version to
  rehearse a bump (D42, the preview6-release decision record). (#130)
- **The session audit log, the skills changelog, and the migration notes follow the main changelog's shape now.**
  `.opencode/audit-log.md` — which had kept a pre-release copy of the changelog in the old dated-subsection
  format — becomes a real audit log: one `## YYYY-MM-DD` heading per working day (a date never appears
  twice), Keep a Changelog categories beneath it, the historical October entries preserved verbatim with
  their original dates and recategorized against their content, and this session's work recorded as the
  first entry. Review verdicts gain a durable in-repo home: `/pr-review` now appends a one-line verdict
  entry per review, so the audit trail survives independent of any hosting platform. In
  `duack-skills/CHANGELOG.md`, same-date entries share one date heading (the two hand-dated 2026-11-30
  sections were drift; the release workflow's promote step already writes exactly one dated section per
  release), and `duack-skills/MIGRATION.md` lists every break as a Before / After / issue table row. No
  library behavior change; entries' content is unchanged. (#129)

- **The vNext plan workspace now lives in `plan/` and its statuses match the shipped code.**
  The retired `docs/plans/vnext/` per-feature tree (index, shared doc, per-section `PLAN.md`/
  `STATUS.md`/`slice.md`, review verdicts) was converted into the `plan/01-vnext/` initiative
  shape: one `overview.md` (problem, metric, ID ranges, the ADR series and gates carried over
  with their stable IDs) plus one phase doc per feature, with every decision renumbered into
  its phase's reserved block and the original ID noted. Statuses were resynced with what
  actually shipped: voice concurrency, 2D positional SFX, user buses, bus unification, and
  named mix states all read Landed (the mix-state core had been left open even though it
  shipped via #46 and #68); the build-time effects experiment reads Blocked pending prototype
  evidence and is queued after the preview.6 NuGet release. The never-landed mix-state
  acceptance (two-backend sample plus human listening) is now tracked as #127, mirroring the
  positional remainder #44. Review verdicts now land as PR/issue comments per the plan
  convention; `tools/plan_check.py` dropped its retired-tree check (tests updated), and
  `AGENTS.md`, `/decision`, `/pr-review`, and the phase template now cite the `plan/` shapes.
  The retired tree's full text stays in git history. (#128)

- **The clock-test fake's unused event no longer warns.** Symptom: `TransitionClockTests`
  declared `IMusicBackend`'s `TrackEnded` event on its fake backend but never raised it, so the
  build warned CS0067 (event never used) on every run. Fix: a `RaiseTrackEnded()` helper
  matching the `MusicManagerTests` fake's precedent, available for tests that need to simulate
  track end. Test-only; no production change. (#124)
- **The story demo is offline; the crossfade demo is the Pages root.** The GitHub Pages site
  (https://ultimateownsz.github.io/Duack/) no longer publishes the scripted web story demo —
  it demonstrated features rather than showcasing the library, and small playable game samples
  are planned to replace it after 0.1.0-preview.6 (see `design/deferred.md`). The crossfade
  demo, which needs no path changes (relative base href), moves from `/crossfade-demo/` to the
  site root; the old link updates to https://ultimateownsz.github.io/Duack/. The sample's
  project and code stay in `samples/` untouched. Workflow-only; no library change. (#121)

- **The skills' frontmatter now validates against the Agent Skills spec, and every skill names
  the shipping package version.** Symptom: all 15 `duack-skills/` skills failed the spec's
  reference validator — the `adapters` skill's description carried an unquoted `core:` (a bare
  `key: value` inside the prose, which YAML reads as a nested mapping), and every skill's
  `metadata.packages` was a flow-style list (`[Duack, ...]`), which the validator's strict YAML
  parser rejects. Who notices: skill consumers re-copying after upgrading — the `metadata.duack`
  stamp now names 0.1.0-preview.6, and any tool with a strict YAML parser can read the
  frontmatter. What to do: re-copy the skills (the stamp is how you know your copy is current).
  The check now runs mechanically in `tools/plan_check.py` when the validator is installed, and
  skips cleanly when it is not; the docs-check workflow installs it, so the gate runs on every
  docs-path change in CI. (#119)
- **Preview breaking has one shape: removal.** The preview-discipline rule in `AGENTS.md` now
  states that `[Obsolete]` is never used during preview — an unused surface is removed (a
  preview break with its own changelog entry) or kept with a stated reason, because deprecation
  attributes only accumulate noise while the API still churns. First applied to the
  loudness-alias (#106) and legacy-readback (#107) removal decisions from the api-reviewer
  surface audit; nothing breaks for consumers in this change itself. (#106)
- **CI can now be run on demand against any branch.** Decision: the CI workflow's
  `paths-ignore` list deliberately skips doc-only diffs (`**.md`, `duack-skills/**`), so a
  docs-only PR never compiles the solution even when the PR exists to validate API claims
  in those docs. Instead of widening what CI runs on (doc-only pushes stay cheap), the
  workflow gains a `workflow_dispatch` trigger: a maintainer can trigger the build + test
  run against any branch, including doc-only PR branches whose API claims need a compile
  check. Push and pull_request behavior are unchanged. (#102)

- **The release workflow now dates the skills changelog's Unreleased section too.**
  Decision: `release.yml` promotes `CHANGELOG.md`'s `## [Unreleased]` into the tagged
  version's dated section automatically, but nothing dated `duack-skills/CHANGELOG.md`'s
  `## Unreleased` heading — the release-time skills refresh had to date it by hand. The
  promote step now rewrites that heading into a dated section (per-change dates are that
  file's purpose) and leaves a fresh empty `## Unreleased` in place, the same rhythm as the
  main changelog; both files are committed and pushed by the one release commit.
  Ships untested on purpose: the promote step runs only on tag pushes, which CI cannot
  exercise; the rewrite logic was verified by local simulation against a copy of the
  skills changelog (with entries and with an empty section), and a missing file now logs
  and leaves the changelog untouched instead of failing the release job. (#103)

- **The playlists skill showed an API that no longer exists.** Symptom: a consumer following
  `duack-skills/playlists/SKILL.md`'s "Embedding in config" section would write
  `new AudioConfigBuilder().WithPlaylists(playlists).Build()` - a method removed with the
  authored `audio-config.json` compatibility (#10), so the copy-paste example did not compile
  and named the internal `PlaylistConfigJsonContext` type. Fix: the section now teaches the
  real shape - playlists travel as standalone files via the source-generated `PlaylistJson`
  (`Serialize`/`Parse`/`TryParse`, AOT/WASM safe) and wire into playback through
  `MusicPlaylistController` + `MusicManager`. Found by re-checking every API claim across
  the 15 skills against `src/` at HEAD (1 finding, 0 unverified claims remain); evidence is
  recorded on the issue. Docs-only; no library behavior change. (#92)
- **A fresh fade-in reported itself as a self-crossfade.** Symptom (dogfooded in the crossfade
  sample): the first `Play` of a track showed the meter as `overworld -> overworld` - a track
  crossfading into itself, which is not what happens (a fresh start fades in from silence; no
  outgoing track exists). Cause: `MusicManager.TransitionFromTrack` fell back to the active
  track's name when no outgoing track existed, so the telemetry named the incoming track as the
  one being faded out. Fix: `TransitionFromTrack` is null when the transition has no outgoing
  track (real crossfades - overlap demotion and the sequenced fade-out - still report the true
  source); the sample's meter shows a dash on the from side and the status line reads
  `Fading in: {track}`. Pinned by `Fresh_start_fade_in_has_no_from_track` on both backend
  shapes. The sample's own wrapper initially defeated the fix: `Game1` coalesced the
  manager's null with a never-null `CurrentTrackName`, so the razor's "Fading in"/dash
  branches were dead code and the first play still read `Restarting: {track}` - the
  wrapper now returns the manager's readbacks unchanged. No test pins the sample UI (the
  razor/`Game1` surface has no headless test surface); the manager contract above is the
  pin. (#95)
- **Pausing during a crossfade now pauses the transition as well as the audio; resuming
  continues the frozen fade from where it paused.** Before (dogfooded in the crossfade
  sample): pausing during a crossfade kept the sequencer running - the transition meter
  kept advancing, the swap fired while nothing was audible, and on desktop the outgoing track kept
  audibly fading behind the paused active one. Cause: `MusicManager.Pause`/`Resume` were a pure
  backend passthrough, so `Update` kept advancing duck easing, the stop fade and the sequencer
  over a paused player. Fix: `Pause` freezes the whole playback state machine at the pause
  intersection (`IsTransitioning` stays true with a frozen elapsed; the desktop backend pauses
  the outgoing instance with the active one) and `Resume` continues the frozen fade from there;
  any new playback intent (`Play`/`Next`/`Stop`) clears the pause, and both backends clear their
  own paused flag on `PlayTrack`. Pinned by four `MusicManagerFadeTests` (freeze, resume
  continues, overlap fade writes stop, stop-resets-pause).
- **The crossfade web sample now dogfeeds pause/resume (Duack #67) head-to-head with the
  crossfade**, so pause/resume no longer relies on a downstream game (monsterprojectweb) for
  its audible test: `P` key / Pause button pauses the active track preserving its exact
  position and resumes from it (`MusicManager.Pause`/`Resume`/`IsPaused`); the transport is ONE
  state-driven button (▶ Play when stopped → ⏸ Pause while playing → ▶ Resume when paused) with
  a separate Stop button for the full teardown, so both contracts stay testable side by side;
  the transition meter gains a stopped state (empty bars, "stopped" label) - after Stop it no
  longer shows a full steady bar that reads like a crossfade still applied, and the playlist's
  active-row highlight follows the live track (playing or paused), so a stopped mix reads as
  stopped in every visual surface. The status line now shows elapsed - total duration (the
  paused state too), the transport row fits four buttons in one row on desktop and stacks
  vertically on mobile, and a brief `↻ looped` badge marks each Repeat=Track restart so
  unattended looping is visible (the README documents that mobile browsers are not supported
  yet). Dogfooded report:
  the core's Stop-mid-crossfade telemetry is pinned clean (MusicManagerFadeTests), the meter
  rendering was the leftover. Web pause is the element's own pause (position readback is the
  element's real clock); desktop pause freezes the clip clock with the instance; pausing
  mid-crossfade pauses the active track in place and the fade continues on resume. The
  crossfade skill documents the semantics.
- **The deferred resume seek was lost when the element refused fastSeek at the swap (#75
  follow-up).** Symptom (web head, console): `[Music] Resuming 'Overworld' at 00:00:14.7
  (SupportsSeek: True)` followed at the swap by `[Duack] Seek to 00:00:14.7693870 failed on the
  platform player; playback continues from the current position.` - and the track counted up from
  00:00. The deferral itself worked (the seek now fires at the swap instead of moving the
  still-fading-out old track), but the swap's `Play(newSrc)` leaves the element loading, fastSeek
  is refused then, and `Seek` treated that first refusal as terminal: the verify loop (built
  exactly for a seek landing mid-load) was never armed, so one refusal lost the resume. Fix: the
  first refusal arms the verify loop like any other not-yet-stuck state and a refused re-apply is
  retried on the following frames instead of ending the verify (only the frame bound ends it, and
  the give-up stays reported); the bound is raised 30 -> 300 frames because a cold src load can
  outlast 0.5 s. A pending seek is also cancelled by `Stop` (no re-applying a position to a
  stopped element for the rest of the frame budget, no spurious "did not stick" line) and by
  `PlayTrack` (a stale target from the previous track must not yank the new track to the old
  spot). Pinned by `Stop_cancels_a_pending_seek` and
  `PlayTrack_cancels_the_stale_seek_of_the_previous_track`. (#76)
- **The desktop clip clock kept advancing while paused, so the readback position drifted by the
  pause duration (#67 defect).** Symptom (dogfooded alongside the #75 resume work): on the desktop
  build, pausing and later resuming context with `Play(name, index, startPosition)` restarted ahead
  of where the audio actually paused - the pause duration was baked into `Position` - while the web
  build resumed correctly. Cause: `SoundEffectMusicBackend.Update` advanced the clip clock whenever
  an instance existed, with no paused guard, while the web backend's `Position` reads the player's
  real (frozen) clock. Fix: the clip clock freezes while paused and continues from the paused
  position on `Resume`; the end detection also guards explicitly on the paused state (a paused
  `SoundEffectInstance` reports `IsPlaying == false`), and the duplicated end-detection `if` left
  by the #67/#71 merge in the same method is dropped. (#76)
- **The resume seek landed on the wrong track on single-instance (web) backends (#67 defect).**
  Symptom (dogfooded in monsterprojectweb): returning from a battle to the overworld with
  ``Play(name, index, startPosition)`` audibly glitched the still-fading-out battle track to the
  resume position, and the overworld track then started from its top anyway. Cause: on a
  non-overlap backend the transition fades the OLD track out FIRST and only swaps to the new
  track when that fade completes - but Play fired the seek immediately after the transition
  began, so it moved the still-playing old track and never the new one. Fix: on a non-overlap
  backend the resume position is deferred (``_pendingResume``) and applied when the sequencer
  swaps to the new track (the fresh-start path, where PlayTrack happens inside Play, still seeks
  immediately; a zero-length fade-out that completes within Play flushes at once, and Stop
  cancels a deferred resume). Overlap backends (desktop) are unchanged. (#75)
- **The web element's async src load ate the resume fastSeek (#75 follow-up).**
  Symptom (same QA round, console evidence): the resume was delegated with the right position and
  `SupportsSeek: True` - and the track still restarted from its top. Cause: the element loads its
  new `src` asynchronously, and a fastSeek that lands before the load completes is reset by the
  load itself (currentTime snaps back to 0 - the browser's documented behavior for a seek before
  loadedmetadata); the seek was accepted (no exception, so nothing reported) and then eaten.
  Fix: the web backend verifies the seek on the following frames and re-applies until the position
  sticks (bounded by `MaxSeekVerifyFrames`; giving up is reported - a wedged element cannot spin
  the per-frame retry forever); tolerance distinguishes a reset (snap to zero) from normal
  playback drift, and a stick is verified once, not reapplied.
- **Preview breaking (audible): mix-state targets are a multiplicative factor layer now,
  not a bus-volume write (#68).** Symptom before: `MixStateManager` applied state targets by
  writing the bus's authored volume (`BusMixer.SetBus`) on every mixer it drives — the same
  number the player's settings sliders write, so states and user settings fought over it:
  `ApplyState("combat")` clobbered a music slider set to 0.3 (the bus volume became the
  state's 0.4), and a slider moved during an in-flight `TransitionTo` raced the per-frame
  ease writes (last writer wins, both plain `SetBus` calls). Now: `BusMixer` gains a
  per-bus state-factor layer (`SetStateFactor`/`StateFactorOf`) that is hot-updated per
  frame by the state layer and folded into the effective-gain resolver at snapshot time —
  `effective = master x bus (user/authored) x state factor x duck x fade` — exactly where
  the duck ratio already lives (read at snapshot time, never folded into the authored bus
  volume), so a slider write to a bus mid-transition survives and both layers compose
  multiplicatively. `MixStateManager` eases FACTORS per-bus with the same one-pole closed
  form (each mixer's own current factor, start-captured per mixer), `ApplyState`/
  `TransitionTo` no longer touch the bus volume, `BusView` gains the `StateFactor`
  contribution so the composition is fully readable, and the telemetry
  (`CurrentState`, `IsTransitioning`, elapsed/duration, `FromState`/`ToState`,
  `UnknownState`) keeps its exact shape. Semantics change (deliberate, preview stage):
  an authored state `music 0.4` now means "multiply the music bus by 0.4" instead of
  "set the music bus to 0.4" — configs that authored states against the flat table
  values get the composed result instead of the replacement; buses a state does not name
  keep their current factor (same omit-means-untouched rule, per layer). Symptom of
  staying on the old contract: the state overwrite assertions in `MixStateTests` fail
  (`VolumeOf` stays 1 while `StateFactorOf` carries the target). The mix-states
  duack-skill documents the new contract; migration pairs and the affected surfaces:
  `duack-skills/MIGRATION.md`. (#68)
- **xUnit analyzer warnings cleaned up in `VoiceLimiterTests` (no behavior change).** Symptom:
  `xunit.analyzers` flagged `xUnit2029`/`xUnit2031` at `VoiceLimiterTests.cs:147-148` —
  `Assert.Empty` over a `Where` filter and `Assert.Single` over a `Where` filter. Now uses
  `Assert.DoesNotContain(collection, predicate)` and the filtering overload of
  `Assert.Single(collection, predicate)`. Test-only; no production change.
- **Overlap crossfades now fade the outgoing track instead of cutting it (#46).** Symptom:
  on an overlap backend (desktop), a playlist switch set the outgoing track's volume to zero on
  the FIRST frame — an audible abrupt stop instead of a crossfade (heard in the dogfooding game:
  leaving the hospital map, whose looping track had just restarted, cut the hospital track dead
  under the overworld). Cause: the overlap path of `BeginTransition` never assigned
  `_fadeOutDuration`, and the track-ended loop-restart path leaves it at 0 — which
  `UpdateOverlapCrossfade` reads as "outProgress = 1", zeroing the outgoing volume on the first
  frame. The sequenced (web) path assigns it and was unaffected. Now the overlap path assigns
  `_fadeOutDuration` with the file's precedence chain: the transition override, else the outgoing
  track's authored `FadeOutSeconds`, else the fast-fade default (0.2s — the outgoing deliberately
  fades faster than the incoming track rises, pinned by the existing
  `Overlap_transition_fades_out_the_prior_track_faster_than_it_fades_in_the_new_one`), extracted
  to `FastFadeOutSeconds`. Pinned by
  `MusicManagerFadeTests.Overlap_playlist_switch_fades_the_outgoing_track_instead_of_cutting_it`
  (red first against the old code). (#46)
- **Player-settings storage failures are reported by default again (#46).** Symptom: a swallowed
  storage failure on the web (a failed localStorage read/save, corrupt stored JSON) was reported
  NOWHERE: the store-level sink is opt-in and `PlayerSettings.Diagnostics` defaulted to
  `NullPlayerSettingsDiagnostics`, so the failure looked exactly like "nothing saved yet" with no
  way to find out why — the dogfooding game's web head hit exactly this (its volume sliders
  appeared to never save, and nothing in the browser console said why). The player-settings skill
  still documented the contract as "failed writes log via Console.WriteLine (not Debug) so they
  survive Release/browser builds" — the null-sink default broke that contract. The facade's
  default is now `ConsolePlayerSettingsDiagnostics` (on KNI, Console routes to the browser
  console, which is where someone debugging a stuck save is looking); tests that need silence
  assign `NullPlayerSettingsDiagnostics` explicitly, and the store-level sink stays opt-in
  (pinned by the existing sink tests). Also fixed the skill's stale "Settings overlay flow"
  sample, which documented `settings.MusicVolume`/`settings.SfxVolume` fields that do not exist
  (the real fields are `MasterVolume`/`MusicMasterVolume`/`SfxMasterVolume` + `CrossfadeSeconds`)
  and a boot sequence that did not layer the saved settings before manager construction; the
  corrected sample shows the bus-table reads the managers actually snapshot. Pinned by
  `PlayerSettingsTests.Diagnostics_default_to_console_so_storage_failures_survive_release` (red
  first). (#46)
- **Mix-state transitions now ease each mixer from its own current volume (#46).** Symptom:
  `TransitionTo` captured every target bus's starting volume from the FIRST mixer only (the
  mixers-"seed from the same table so they agree" assumption), then wrote the same eased value to
  every mixer. A real two-manager consumer (the dogfooding game, monsterprojectweb) diverges the
  mixers on purpose — its settings push writes the player's volumes onto one mixer each (music on
  the music mixer, sfx on the SFX mixer) — so a transition toward such a bus eased the second
  mixer from a volume it was never playing: the first frame audibly jumped off the player's
  setting (observed: the player's 0.6 bus jumped toward the value the authored 1.0 start implies,
  0.73, instead of easing 0.6 → 0.7). Now the starts are captured per mixer (one start map per
  `BusMixer`) and each mixer's ease runs from its own baseline; the absolute closed-form curve and
  the settle-at-duration telemetry are unchanged, and mixers that agree behave exactly as before.
  Found by dogfooding (consumer test `MixStateDogfoodTests` in monsterprojectweb); pinned upstream
  by `MixStateTests.TransitionTo_EasesEachMixerFromItsOwnCurrentVolume`. (#46)
- **An interrupted mix-state transition reports its origin instead of null.** Symptom:
  starting `TransitionTo` while another was still running read `FromState = CurrentState`,
  which is null mid-transition, so the interrupting transition's `FromState` was null —
  wrong telemetry for debug HUDs or transition-gated logic, with the audio easing
  unaffected. `FromState` now reports the interrupted transition's target as the state
  being left. Repro to re-verify:
  `TransitionTo_InterruptingAnInFlightTransitionReportsTheInterruptedTargetAsFrom` in
  `MixStateTests`. (#60)
- Fixed the CS0067 build warning in the mix-state tests: the headless backend fake's
  `TrackEnded` event was declared but never used. The fake now mirrors `MusicManagerTests`
  with a `RaiseTrackEnded` helper that invokes it, so the event a completion test would fire
  exists without a pragma. Test-only change; no behavior touched. (#46)
- The README's playlist example no longer teaches the wrong `Repeat` mode. Symptom: the
  "automatic sequencing (track intro --> loop)" snippet authored a two-track
  `battle-sequence` with `PlaylistRepeatMode.Track`, but repeat is playlist-level, so the
  intro looped forever and `battle-loop` never played — the opposite of the comment. The
  example now matches the playlists skill: a three-track intro -> loop -> victory sequence
  with `Repeat.Off`. Repro to re-verify: with the old snippet, let `battle-intro` end and
  hear it restart (the controller's `Advance` early-returns under `Repeat=Track`); with
  the fixed snippet, the loop track follows the intro. Docs only, no behavior change, so no
  test ships; the API itself is already pinned by `MusicManagerFadeTests` and the
  `MusicPlaylistController` sequencing tests. (#51)
- **A call-level `fadeInSeconds` now outranks the track's authored `FadeInSeconds`.**
  Symptom: `Play(name, fadeInSeconds: 0.8f)` on a track authored with
  `FadeInSeconds = 0.4f` faded over 0.4s — `Update` overwrote the call's fade with the
  track's before `BeginTransition` consumed it, so the consumer's runtime intent was
  silently discarded (the playlists skill's "overrides track fade" claim was inverted).
  Precedence is now call-level > track-level > `CrossfadeSeconds`, matching how the call
  already outranked the config-level default. Also fixed in the same path: a `Play` with
  a call fade that never started a transition (same-track re-request) leaked its fade
  into the *next* transition; the call fade is now consumed by its own transition or
  discarded when `Play` returns. Repro to re-verify:
  `Call_level_fade_in_overrides_the_track_fade_in`,
  `Track_fade_in_applies_when_the_call_omits_a_fade`, and
  `A_call_fade_never_leaks_into_a_later_transition` in `MusicManagerFadeTests` (both
  overlap and sequenced backends). (#52)
- **Every screen now loads clean — the entry cues land on their own screen too** (maintainer
  ruling, Nov 25, human listening round 2, extending the KO fix to the story's ENTRY
  transitions). Symptom: the same Sfx-over-switch bleed existed at walk→notice (the notice
  cue played into the freshly loaded notice screen), notice→dialog (the first line's cue)
  and dialog→battle-intro (the battle-start sting) — each transition frame carried BOTH the
  sfx and the scene switch, the same overlap the KO fix removed. Fix: `StoryController` now
  runs the same beat pattern on every entry — the cue fires while the OLD screen is still up
  (`NoticeCueBeatSeconds`/`DialogCueBeatSeconds` 0.5 s, `StingBeatSeconds` 0.6 s; the storyline
  loop is ~1.6 s longer per full pass), and the switch frame one beat later carries the scene
  change and NO sfx. The battle-music crossfade still starts with the sting (both heads key
  on `BattleStartCue` itself), firing a beat earlier on the dialog screen; the intro screen
  keeps its `BattleIntroSeconds` pause. Space still kicks a pace break's exit cue off
  (skipping the wait), but no beat — entry, ending, or the battle — can be skipped;
  `Restart()` and a new battle clear all beat state. Pinned headlessly: the full-loop
  no-mixed-frames pin (no frame ever carries both a cue and a scene/music switch) plus
  per-beat pins for all three entries. (#36)
- **Beats let each cue finish instead of clipping it at the switch** (maintainer clarification,
  Nov 25, human listening round 4: the no-bleed rulings D27–D29 mean "no lingering sound
  reaches the next screen", NOT truncation; the change should make sounds play the way a
  player expects, not act as a workaround). Symptom: the battle-start sting's tail was
  clipped at the dialog→intro switch (the 0.6 s beat equaled the cue, so the switch-frame
  `Stop()` chopped it) and the notice cue was cut roughly in half at the walk→notice switch
  (0.5 s beat vs a 1.08 s asset); a drawn 1.73 s hit-2 could also be clipped by the
  battle-ending beat's 1.2 s. Fix: every beat is sized to its cue's shipped asset plus one
  named tail margin (`BeatTailSeconds` 0.10 s, documented as covering the Update tick
  boundary): `NoticeCueBeatSeconds` 0.5 → 1.18 s, `StingBeatSeconds` 0.6 → 0.70 s, and the
  battle-ending beat gains its own constant `BattleEndingSeconds` = 1.83 s (longest hit
  draw) instead of reusing `BattleRoundSeconds`. `ISfxBackend` exposes no completion
  telemetry, so the beats are sized from the shipped WAVs (event-driven switching needs
  per-playback handles — the deferred experiment). The storyline loop grows ~1.41 s
  (~24.5 s); heads' `Stop()` on scene change stays and now cuts nothing. Pinned headlessly
  against the shipped WAV durations (`Every_beat_outlasts_its_cue...`). Pre-existing,
  confirmed, not fixed here (out of scope): the `dialog` cue has no shipped asset, so it
  silently plays nothing. (#36)
- **The KO hit no longer bleeds over the walk screen** (maintainer ruling from human
  listening, Nov 25: no cue from a finished gameplay screen may survive into the next
  screen). Symptom: play either sample head through a battle; on the KO, the fainting
  "hit" cue played over the freshly loaded walk screen while the music crossfaded back to
  the overworld — the classic XNA/MonoGame forum complaint about one-shots overlapping a
  freshly loaded screen. Fix: `StoryController` gains a battle-ending beat — the fainting
  tick returns the plain hit frame (the battle screen stays up and the music is still the
  battle track, so the KO is heard on the battle screen), and only the NEXT round tick
  (~1.2 s later) returns the walk-switch frame carrying the overworld music and NO sfx.
  The ending beat resets on `Restart()` and `EnterBattle()` and, like the battle itself,
  cannot be skipped by Space. Entry stings are untouched. The heads' dead
  "duck only when no music switch" exception in `ApplyFrame` (no frame carries both an sfx
  and a music switch anymore) was simplified away: every story cue now ducks. Pinned
  headlessly in `Duack.Sample.Tests` (KO-on-battle-screen, clean walk switch, no skip,
  mid-ending restart). (#36)
- The web sample's (`M`/`N`) no longer rely on nullable-dereference
  suppression of `CS8602` warnings: they use the same post-initialization idiom
  (`_sfx!`) the story loop already uses, so the sample head builds warning-clean. Also makes
  `SampleAudio`'s `System.Linq` usage explicit instead of implicit-usings-dependent. No
  library behavior change; sample code only. (#36)
- `BusMixer.SetBus` no longer fires the `Changed` event when the volume value is unchanged -
  a per-frame hot-update loop re-notified all subscribers every frame. Creating a bus by the
  first call still notifies (it is a state change). Repro: set the same value twice and
  assert one event (BusMixerTests.SetBus_SameValueOnKnownBus_SecondCallDoesNotRaiseChanged). (#32)
- Documented (no behavior change, pinned by test): `BusMixer.SetBus` on an unknown name
  intentionally creates the bus - it is the authoring surface, matching the
  `DuckMixer.ReloadSources` hot-update pattern - while `Resolve` on unknown names falls back
  to SFX and reports via `BusFellBack`; the asymmetry between authoring (creates) and
  routing (falls back loudly) is deliberate. (#31)
- **PR #22 review findings (#25–#29).** `tools/plan_split.py` no longer treats a `##` line
  inside a fenced code block as a section (regression test:
  `test_fenced_heading_is_not_a_section`; repro was a plan example line
  `## 9. Slice Z — Fake` producing a `fake/` folder and vanishing from `SHARED.md`).
  `AGENTS.md` now names the split shape (`README.md` index, `SHARED.md`, one
  `<slug>/PLAN.md` per part) instead of pointing at "the shape above".
  `plan/01-vnext/` gains `phase-01-vnext-slices.md` (the phase that was advertised
  without a doc) and `tools/plan_check.py` now link-checks `docs/plans/` too, so the
  vNext workspace is no longer invisible to the walk-test check.
  The folder convention is stated identically in `docs/plans/vnext/README.md`,
  `SHARED.md` and `plan/01-vnext/overview.md` (folder with `PLAN.md` from the split;
  `STATUS.md`/`slice.md` when its work starts), matching the shipped tree.
  voice-concurrency's status in `docs/plans/vnext/README.md` and its `STATUS.md` now states the
  code lives on the unmerged `feat/voice-concurrency` branch (pushed at `29aa0c6b`),
  not merged into `master`.

### Changed

- **Every skill now says what to install and where the feature works.** Who notices: a
  consumer picking one `duack-skills/` guide — before, only the audio-core guide carried
  `dotnet add package` lines, so the ducking or spatial skill never told them which
  packages that feature needs or whether it works on desktop, the browser/WASM head, or
  both. What they need to do: re-copy the skills. Each of the 15 skills now carries a
  "Where this works" line verified against the code (the cli skill is desktop-only
  tooling, installed as a dotnet tool; the web head reports no track duration; desktop
  crossfades overlap while the web head sequences), an install block naming exactly the
  packages the feature needs, and a `metadata.packages` frontmatter list so tooling can
  match a skill to the installed packages. The repository also carries the skills.sh
  discovery contract now (`skills.sh.json` declaring `./duack-skills`), so the one-liner
  `npx skills add ultimateownsz/Duack` installs the skills with any agent in the open
  skills ecosystem — before, the installer only found them through an undocumented
  fallback. The `duack-skills/` README leads with the one-liner. Every skill also declares
  `license: MIT` in its frontmatter, so a consumer copying `duack-skills/` into their project
  carries the license with it instead of leaving it behind in the repository's root `LICENSE`
  file. Docs-only; no library behavior change. (#100)
- **The crossfade web sample now authors its playlists through the playlist skill's auto-build
  API** (`AudioLibrary.BuildPlaylists`) instead of hand-rolling a `PlaylistConfigBuilder` loop
  over the discovered tracks: same one-single-track-playlist-per-track shape (Repeat=Track,
  context = track name), all-tracks bag skipped so the sample's 1/2/3 addressing is unchanged.
  Together with the pause/resume integration (P key / Pause button) the sample now exercises
  the playlist skill's current authoring API and the #67 pause/resume surface head-to-head with
  the crossfade, without a downstream game. Sample-only; no library behavior change.

### Added

- **The packages ship IntelliSense.** Who notices: anyone installing `Duack`, `Duack.MonoGame`,
  or `Duack.KNI` - until now no shipped project generated an XML doc file, so the IDE had
  nothing to show for any public member. What they need to do: nothing; the `.xml` rides
  beside the assembly inside the nupkg. The three shipped projects set
  `GenerateDocumentationFile`, a CI step packs each and asserts the nupkg carries a
  non-empty `<PackageId>.xml` (this is the initiative's pinned metric, now enforced
  mechanically), and the public members the api-reviewer audit found undocumented -
  `MusicManager.IsPaused`/`Stop(float?)`, `KniMediaPlayerHost`, `WebPlayerSettingsStore`,
  `FilePlayerSettingsStore.Save/Clear`, `InMemoryPlayerSettingsStore`, and the
  `SoundEffectAudioInstance` members - carry their contracts now, `<inheritdoc/>` where the
  owning interface has the prose. Turning the compiler on also surfaced the members the
  audit's sample didn't enumerate — the full CS1591 list (31 members: the WebAudio interop
  surface, backend ctors, `CuePlay`, `MediaEndState`, the settings-selector branch, the
  diagnostics sinks, and the sequencer readbacks) is closed too, so the 0-undocumented
  metric holds mechanically, not by sampling. The pre-existing `<param>`/`<returns>`
  prose-style drift and the stale/ambiguous crefs (CS1573, CS1584, CS0419) are deliberately
  out of scope (a separate change, per the docs-writer pass). The CLI tool package joins the
  set too: `DuackCli` generates its XML (`duackcli.xml`, assembly-named), the CI check covers
  it, and its public surface — the loudness analyzer operations, the five alias facades, and
  the loudness records — carries its contracts. No runtime behavior change: comments and
  build flags only; the CI check is the failing-first evidence (it errors on a package with
  no XML file). (#104)
- **Copied skills now carry a version stamp, their own changelog, and migration
  notes.** Every `duack-skills/<topic>/SKILL.md` gains a `metadata.duack` frontmatter
  field (0.1.0-preview.5, the package version its samples were last verified against;
  a stale copy against a newer package should be re-copied) plus one intro line telling
  the consumer what the field means. The field rides under the Agent Skills specification's
  `metadata` map, so Claude Code and OpenCode accept it by construction instead of hitting an
  unknown key. `duack-skills/CHANGELOG.md` records one dated line per skill per change, seeded
  from the recent preview-breaking changes (the flat bus table, the "sfx" duck fold, the
  mix-state factor layer), and the directory copy now ships it on purpose — a stale-copy
  consumer lands on the changelog. `duack-skills/MIGRATION.md` collects every breaking change
  since the last shipped preview as old to new pairs (`AudioConfig.MasterVolume` to
  `config.Buses[BusNames.Master].Volume` and the rest), linked from `duack-skills/README.md`.
  The `docs-writer` brief names the skills changelog in its surface list and states the
  coupling expectation: a diff touching public API surface touches the matching skill and
  skills-changelog line, or says why not. Docs-only change; no library behavior moved. (#83)
- **Desktop music seek: decode-from-offset (#70).** PR #67's contract reports seek per backend
  (the web head seeks via the browser player; clip backends reported false). But a desktop
  `SoundEffect` holds the whole decoded PCM buffer in memory, so seek is implementable there
  too - Duack's cross-platform adapter goal says the same addition works on both heads. The
  new `ISeekableAudioClip` capability (additive, the `ISfxPositionalBackend` pattern) lets a
  clip create an instance from a freshly decoded buffer that starts at the offset:
  `SoundEffectMusicBackend.SupportsSeek` is true over such a clip and `Seek(position)` swaps
  only the active instance - the replacement starts before the old stops (no audible gap),
  volume/pitch carry over (an in-flight crossfade keeps fading), a paused backend stays
  paused, and the readback clock is set (not accumulated) so `Position` is exact after the
  seek. OGG decodes from the offset via NVorbis (forward `SamplePosition` seek, sequential
  decode-and-discard as the fallback), WAV byte-slices the payload
  (`OggPcmWav.SliceWav`, sample-frame rounded - `TimeSpan` tick quantization must not shift
  the offset). Offset-decoded buffers are transient (not cached): paired with their instance
  and released when the backend disposes it, so steady-state memory is unchanged. Costs,
  recorded deliberately: a deep seek decodes-and-discards the skipped portion (right for rare
  context-resume seeks, wrong for a scrub UI) and allocates one transient full-PCM buffer
  until the rebuilt instance is released. An unseekable clip or a failed decode reports and
  changes nothing. Closes #70.
- **Playback position, duration, seek, and context resume (#15).** `MusicManager` exposes
  `Position` (TimeSpan), `Duration`, `SupportsSeek`, and `Play(name, startIndex,
  startPosition, fadeInSeconds)` so leaving a context can resume the same track at the same
  audible spot (the battle-interrupt case: capture playlist + track index + position on exit,
  `Play(..., startIndex, startPosition)` on return). Backends report capability honestly: the
  web `MediaPlayerMusicBackend` rides the platform player's position and seeks it (KNI 4.3.9001
  has no managed seek, so the adapter drives the browser `<audio>` element's `fastSeek`
  through the platform seam — fail-soft, a failed seek reports and changes nothing);
  the clip-based `SoundEffectMusicBackend` cannot seek a `SoundEffectInstance`, so its
  `SupportsSeek` is false, `Seek` (and a resume position) are reported no-ops and the track
  restarts from its top — the track+index part of the resume still works. `Duration` on the
  clip backend comes from the new optional `IAudioClip.DurationSeconds` (implemented by the
  MonoGame adapter via `SoundEffect.Duration`; null/zero when the clip cannot know).
  `MusicManager.Seek` returns false on an unseekable backend without touching anything.
  The track-duration duack-skill documents the TimeSpan surface and the per-backend
  capabilities. (#15)
- **Playlist name exposure and fallback report (#56).** `MusicManager` now exposes
  `CurrentPlaylistName` — the name of the playlist the controller is running, or null when
  stopped — so the per-frame re-trigger guard compares playlist to playlist:
  `PlaylistTrack.Name` is a track name and only equals the playlist name for a single-track
  playlist named after its track (the auto-built scene playlists), so guarding on it with a
  multi-track playlist re-plays the sequence from the top on every frame. `MusicPlaylistController.Play`
  on an unknown or empty playlist still stops and stays idle rather than throwing, but now
  raises `PlaylistFellBack` with the requested name before stopping — the `BusMixer.BusFellBack`
  precedent applied to music, so a typo that silently stopped the running music is findable.
  `MusicManager` forwards the event; `Stop` and successful plays do not raise. The crossfade
  duack-skill documents the single-track caveat of the `CurrentTrack?.Name` guard, and the
  playlists duack-skill documents the `PlaylistNames`/`TrackNames` consumer-constants
  convention. (#57)
- Added the "Authoring playlist names" section to the playlists duack-skill: where a
  playlist name comes from decides how to address it — auto-built names (from the audio
  root or manifest) belong to strings/constants so a dropped track stays a no-code
  change, while hand-authored playlists fit the game-side enum adapter the mix-states
  skill documents. Docs only; no behavior change. (follow-up to the mix-states skill,
  PR #47)
- **Named mix states (#46), core.** Authored per-bus target vectors with named states —
  the standard game pattern of peace/combat/low-health mix identities over the same buses —
  with no runtime capture: the authored config is the snapshot.
  `AudioConfigBuilder.WithMixState(name, s => s.Bus("music", 0.4f).Bus("ambience", 1f))`
  authors into the new `AudioConfig.MixStates` table (clamped by `Build` like every volume),
  and the new `MixStateManager` applies them: apply instantly with `ApplyState(name)` or
  ease over a duration with `TransitionTo(name, seconds)` — the one-pole smoothing formula
  `g(t) = target + (start − target)·e^(−t/τ)`, `τ` mapped so the ease settles exactly at its
  stated duration — advanced by its own once-per-frame `Update(unscaled dt)` like the fades
  and ducks. Telemetry follows the crossfade pattern: `IsTransitioning`, `ElapsedSeconds`,
  `DurationSeconds`, `FromState`/`ToState`, plus `CurrentState`. States write **both** runtime
  bus mixers (the new additive `MusicManager.Buses` readback mirrors `SfxManager.Buses`),
  ride the same single effective-gain resolver — duck contributions stay live on top and
  player settings still layer over the state targets — and leave buses a state does not name
  untouched. Unknown state names report loudly instead of failing silently: both methods
  return `false` and raise `MixStateManager.UnknownState`, touching nothing. The player
  settings overlay carries authored states over. Shipped with the `mix-states`
  duack-skill. Remaining acceptance on #46: the two-backend sample (state transition under a
  crossfade) and human listening on both heads, worst-moment standard.
- Added the `spatial` duack-skill (`duack-skills/spatial/SKILL.md`): a self-contained guide
  to the 2D positional SFX surface — `SetListener`/`PlayAt` world placement, the pan and
  distance knobs in `SpatialConfig`, moving sources via `SfxSpatialVoice`, and the mute
  floor. Completed the `duack-skills/README.md` topic index: it now lists every shipped
  topic, including the previously omitted `track duration` and `concurrency`. Docs only;
  no behavior change. (#34)
- **2D positional SFX (#34).** `SfxManager.SetListener(x, y)` + `ListenerPosition` readback
  anchor the listener; `SfxManager.PlayAt(cue, x, y, ...)` places a one-shot in the world and
  returns an `SfxSpatialVoice` whose `SetPosition(x, y)` re-mixes the live voice as it (or the
  listener) moves. The distance gain composes through the same chain every play uses — one
  chain, after the resolved bus gain and the live duck ratio — so a positional cue rides user
  buses and ducking unchanged; at or past the authored `MaxDistance` (the mute floor) the play
  composes to zero and reports through `ZeroEffectiveGain`, consuming no voice slot. Pan
  reaches backends through the additive `ISfxPositionalBackend` seam (same pattern as #38):
  the package `SoundEffectSfxBackend` and the web `WebAudioSfxBackend` both apply it — web
  through a per-voice `StereoPannerNode`, desktop through `SoundEffectInstance.Pan` — and a
  backend without the seam plays the composed volume mono-centered. Authored via
  `AudioConfigBuilder.WithSpatial(new SpatialConfig { ... })` (reference/max distance, rolloff,
  pan distance/saturation, distance model linear/inverse — two knobs and two models shipped
  per the slip-rule defaults; all curve parameters are debrief-tunable, revisitable until
  Gate 0). Known limitations, recorded deliberately: the desktop platform pan is a linear
  channel taper while the web panner is constant-power, so the same pan value reproduces
  slightly different L/R gains per backend (an ADR-8-style documented acoustic difference,
  not recombined until listening evidence asks); a live voice whose source trails past the
  mute floor is silenced, not stopped, its slot freed by the limiter lifetime; and a voice's
  remix record is dropped after twice the assumed one-shot lifetime, so a cue longer than
  that keeps sounding but stops following its position.
- **Preview breaking (audible): a duck source targeting `"sfx"` now scales the fixed
  (un-routed) SFX path too.** Symptom before: with a duck source authored as
  `Target = "sfx"`, only bus-routed plays dipped; plain `SfxManager.Play(cue)` (the fixed
  path, what every project without user buses uses) ignored the duck entirely — the same
  authored config did different things depending on how a cue was routed. Now the fixed path
  resolves on the `sfx` bus entry like any other bus, so the duck ratio applies to it
  equally (Gate D fold: one semantic, one path). What breaks for consumers: existing mixes
  whose duck sources name `"sfx`" get audibly quieter fixed-path cues while that duck is
  active — no code change required, but re-listen to any `"sfx"`-targeted duck source; duck
  sources targeting `music` (the default) or another bus are unaffected, pinned both ways in
  tests. Zero-gain interplay: such a play can now compose to zero (e.g. ratio 0) and then
  reports through `ZeroEffectiveGain` like every other silent play instead of playing
  inaudibly. (#36)
- **Preview breaking: one resolver — `BusMixer` now owns the whole bus table.**
  `SfxManager.Buses` (the `BusMixer`) seeds the fixed `master`/`music`/`sfx` entries from
  the config table alongside the user buses, and both managers resolve every bus — fixed
  three included — through that one mixer chain (master → bus volume → mute/pause): the SFX
  path composes `master gain × bus gain` per play, `MusicManager` composes master × music
  gain per frame. What breaks for consumers: `BusView` **gains a `DuckRatio` field** (any
  code constructing, pattern-matching or deconstructing a `BusView` must add it), and
  `SfxManager`'s `ZeroEffectiveGain` now also fires for the fixed (un-routed) SFX path when
  it composes to zero — pinning the zero-fold that path already had via the fixed SFX bus.
  The `SfxManager.MasterVolume`/`SfxBusVolume` and `MusicManager.MasterVolume` hot-update
  properties keep compiling and behave the same, but are now thin delegating writers into
  the mixer's `master`/`sfx` entries (`BusMixer.VolumeOf` is the new read side), so setting
  e.g. `SfxBusVolume` and `Buses.SetBus("sfx", v)` touch the same single storage instead of
  two parallel floats. Readback unification: `Buses.Views` carries, for every bus including
  the fixed three, the effective gain and the live duck contribution (`DuckRatio`, read from
  the duck system at snapshot time — duck ratios never embed in bus state);
  `MusicManager.DuckRatioFor` stays and delegates unchanged. `MusicManager` keeps its own
  mixer state seeded from the same table (constructor signatures are frozen), so per-bus
  mute/pause state is per-manager and volumes are snapshotted from the table at
  construction, as before. No audible change in this commit: duck sources still scale only
  the buses they target; the `"sfx"` fold lands as its own preview-breaking note with the
  next entry. (#36)
- **Preview breaking: volumes now live in one flat bus table.**
  `AudioConfig.Buses` (a `Dictionary<string, BusConfig>` with lowercase, Ordinal-compared
  names) is THE one storage for every bus volume: it comes pre-registered with the
  `master`/`music`/`sfx` entries, and user buses authored via
  `AudioConfigBuilder.WithBus(name, volume)` land in the same table
  (`BusConfig { Volume }`; `Sanitize`/`Build` clamp every table volume to [0, 1] as before).
  What breaks for consumers: the dedicated `AudioConfig.MasterVolume`,
  `MusicConfig.MasterVolume` and `SfxConfig.MasterVolume` properties are **removed** — read
  and write `config.Buses[BusNames.Master/Music/Sfx].Volume` instead;
  `SfxConfig.Buses` is **re-typed** from `Dictionary<string, float>` (its own storage) to
  `Dictionary<string, BusConfig>` (a reference to the same one table, wired by `AudioConfig`,
  null when a `SfxConfig` is constructed standalone) — `sfx.Buses["ambience"] = 0.4f` no
  longer compiles; use `buses["ambience"].Volume = 0.4f` on the shared table; and
  `MusicConfig` gains the same `Buses` table reference so `MusicManager` construction is
  unchanged. Symptom of staying on the old members: `CS0117`/`CS1061` compile errors on
  `MasterVolume` and `CS0029`/`CS1503` on the old side-dictionary writes. No audible
  behavior change: `WithMasterVolume`/`WithMusicMasterVolume`/`WithSfxMasterVolume`/`WithBus`
  keep their exact signatures as thin writes into the one
  table (`WithBus("master", v)` replaces the same single entry), and the runtime still
  composes the fixed fields from the table values exactly as before. (#36)
- **The sample heads are non-interactive demos now** (maintainer ruling, Nov 25, human
  listening round 3: the storyline auto-plays, so the keyboard controls were dead surface
  advertising an interaction that does not exist). Removed in both heads: Space
  (advance/skip), R (restart), S (random cue), 1/2 (playlist), M (ambience-bus mute), N
  (sfx-bus mute — including the web head's `SetBusVolume` push), and the ESC exit branches,
  plus all keyboard plumbing that served only them (`WasKeyPressed`, `_previousKeyboard`,
  `KeyboardState`, the XNA `Input` using). The story advances solely on its timers;
  `StoryController.Advance`/`Restart` stay public on the engine-free core (their semantics
  are pinned headlessly; no head calls them). The unified one-mixer-path acceptance stays
  visible without interaction: each scene switch now prints ONE line combining the scene
  name with the shared bus readback
  (`SampleAudio.DescribeBuses`: master/music/sfx + ambience with live gains and duck
  ratios). No library behavior change; `WebAudioSfxBackend.SetBusVolume` remains the web
  seam surface (pinned in the adapter tests) — its sample caller is what was removed. (#36)
- `BusMixer.SetBus` change detection compares volumes bit-exactly
  (`BitConverter.SingleToInt32Bits`) instead of `==`: no behavior change (both values pass
  the same clamp, and the warning the change answers is about tolerance, which change
  detection must not apply) - it makes the exactness intent explicit and answers the
  float-equality analyzer warning. Ships with no new test because the behavior is covered by
  the existing same-value/different-value `Changed` pin tests. (#31)
- Skills and code comments are now self-contained descriptions of behavior, without
  references to internal planning artifacts. Docs only; no behavior change. (#31)
- Removed `planner` skill from `duack-skills/` — planner is repo tooling for project-specific planning workflow, not marketplace content. Users keep local copy at `.vibe/skills/planner/` or equivalent. No behavior change. (#35)
- **The concurrency example is clickable (#38).** `Duack.Sample.Concurrency` grew three
  on-screen buttons — **ONE** (single cue), **BURST** (the 50-cue stress burst), **STOP**
  (silence everything mid-listen) — so the human listening check no longer requires knowing
  the keyboard bindings; Space/T/Escape keep working and Escape still exits. Labels use the
  same no-asset 3x5 pixel-glyph approach as the seven-segment counter (the project
  deliberately has no content pipeline). Sample-only: no library behavior change, and the
  sample has no headless test surface (MonoGame `Game` needs a real window) — the click path
  is verified by the human listening check itself.
- **Audible voice stealing and web voice aging (#38).** A stolen voice is
  now silenced, not just unbookkept: the optional additive `ISfxVoiceControlBackend` seam
  (`PlayTracked` returning a handle, `StopVoice`) is implemented by `SoundEffectSfxBackend`
  (handle = the started instance) and by `WebAudioSfxBackend` (handle = the JS source id; the
  WebAudio bridge gains `playSourceTracked`/`stopSource` and keeps a per-source registry, so
  one voice can be stopped without `StopAll`). `SfxManager` stops a chosen victim through the
  seam before starting the new voice and falls back to slot-only stealing when the backend
  does not implement the seam — the observable config/result API is identical across backends
  (the same additive-capability pattern as the bus-volume work, #32/#36); only the acoustic
  result differs. Contract notes: `IWebAudioNative`
  implementors must add `PlaySourceTracked(string, float, float): long` and
  `StopSource(long)`; the per-source JS registry is cleaned on `onended`, `stopSource` and
  `StopAll`, and stopping an already-finished or unknown handle is a no-op.
  The web head (`Duack.Sample.Web`) now authors the voice limits (global cap 8, 1 s assumed
  lifetime, oldest stealing) and ages them by calling `SfxManager.Update(unscaledDt)` every
  frame — previously the web head never aged voices, so a sustained burst would have
  saturated the cap forever. Real-browser listening check for the web head and the desktop
  `Duack.Sample.Concurrency` stress example remain pending (human verification).
- **Sample demo: the fixed sfx bus and the user buses through one mixer path.** The demo
  heads now surface the bus unification through the shared storyline: both heads' HUD/debug
  line prints one `SampleAudio.DescribeBuses(_sfx.Buses)` readback (pinned in
  `Duack.Sample.Tests`) listing every bus of the resolved table — `master`, `music`, the
  fixed `sfx` and the user `ambience` bus — with live effective gain and duck contribution,
  so the fixed bus and the user bus are shown through the same `BusMixer.Views` machinery.
  Hot mute got the same treatment: the desktop head keeps `M` (ambience) and gains `N`
  (fixed sfx bus) through the identical `_sfx.Buses.SetMute` path, and the web head mirrors
  both keys — with `N` also pushing the bus volume into the WebAudio seam
  (`WebAudioSfxBackend.SetBusVolume`), so currently playing one-shots dip live in the
  browser while the desktop stays arithmetic-only (applies from the next play), the
  documented cross-backend difference. Bus-targeted ducks stay out of the sample per the
  Nov 22 maintainer call; the `sfx` fold stays pinned in core tests only. (#36)
- **Web sample prefetch: no first-play waits after the start gesture** (maintainer ruling,
  Nov 25, human listening round 5: the first music track started with an audible network
  delay on the web head - the desktop loads all Content up front). Investigation found the
  SFX side already prefetching: `WebAudioSfxBackend`'s constructor (which runs after the
  boot-screen gesture, `Index.razor.cs`) hands every cue URL to the bridge in one call and
  the JS `preloadBuffers` fetches + `decodeAudioData`s all of them up front - now pinned
  headlessly. The music path is the honest subset, like D18: the KNI
  `MediaPlayer`/`IMediaPlayerHost` seam (`KniMediaPlayerHost.cs`) exposes only
  `Play(uri)`/`Stop` - no preload/dual-buffer capability - so the BlazorGL `<audio>` fetches
  its OGG on first play. What landed: `WarmHttpCache(urls)` on the backend/bridge
  (`IWebAudioNative` contract addition, JS bridge `warmHttpCache` fetches, fire-and-forget)
  and the sample warms every track URL right after the start gesture, so the first track
  starts from the browser HTTP cache (~3.4 MB of demo OGGs) instead of the network.
  Documented residue (ADR-8 pattern): the element's one-time OGG decode on first play
  remains, and no pin can cover browser fetch behavior - it needs the human browser check.
  Dispose semantics extended: `IWebAudioNative.ReleaseAllBuffers()` + JS
  `releaseAllBuffers()` (contract additions), and `WebAudioSfxBackend.Dispose` now releases
  the JS-side decoded SFX buffers (~1.4 MB for the demo set) instead of leaking them.
  (#36)
- **Per-bus gain nodes on the web SFX head.** The WebAudio JS bridge now keeps one
  persistent gain node per bus of the playing chain — the fixed `sfx` node every play's
  per-source gain routes through into the `master` node, then the destination — instead of
  connecting each source straight to the destination, and gains a `setBusVolume(bus,
  volume)` bridge call with a matching `WebAudioSfxBackend.SetBusVolume` (clamped to
  [0, 1], 3 ms ramp inside JS) so a live bus volume change moves the currently playing
  voices through that node, not only future plays. Contract change: `IWebAudioNative`
  implementors (custom test fakes, alternative bridges) must add
  `SetBusVolume(string, float)`; `ISfxBackend`/`ISfxBackend.Play` are unchanged and the
  per-play volume the core hands the backend is applied exactly as before, so the
  observable API is identical across backends. Honest subset (known limitation): the core
  seam hands the adapter only the fully composed per-play volume — no bus name — so of the
  flat table's buses only the fixed `sfx`/`master` chain carries audio today; user-bus
  nodes are created on demand and ready to drive, but nothing routes into them until the
  core seam passes the resolved bus per play (a core `ISfxBackend` contract change, out of
  this adapter's scope). Real-browser listening still pending: the headless seam tests pin
  the bridge calls, not the JS audio graph. (#36)
- **User-defined buses.** `AudioConfigBuilder.WithBus("ambience", volume)`
  names any number of buses under the existing chain; `SfxManager.Play(..., bus: "ambience")`
  routes a cue by per-play argument; contexts stay music-only.
  `SfxManager.Buses` is a `BusMixer` with per-bus volume, `SetMute`, `SetPaused` and a global
  `MasterMuted`, all hot-updatable and reported through per-bus readback views (`Views`) and a
  `Changed` event so a frontend mixer can render this state without owning it. Unknown bus names
  fall back to the SFX bus and raise `BusFellBack`; a play whose composed effective gain is zero
  raises `ZeroEffectiveGain` (no backend call, no duck) instead of audibly disappearing. Ducking
  extends to buses: `DuckSourceConfig.Target` names a bus (`"ambience"`) instead of the music, and
  `DuckMixer.BeginDuck`/`EndDuck` are ref-counted so overlapping duck holds cannot release the
  duck early. Known limitation: per-bus active-voice counts need backend completion telemetry the
  `ISfxBackend` seam does not expose yet and are deferred. The sample demo covers bus routing
  and the mute/hot-volume path; no bus-targeted duck is demoed until a real project proves
  that scenario. Human listening on the ambience sample still pending. Bus-targeted ducks
  (`DuckSourceConfig.Target` on a bus) are carried unvalidated: no worked example in the
  skills until a real project proves the dialogue-style scenario. (#31)
- Sfx full-suite notes: `DuckMixer.Set(name, false)` now also clears ref-counted holds
  (releases like `ReleaseAll` for that source, at that source's release constant); the fixed
  SFX path (`Play` without `bus`) stays outside bus-duck composition, so a duck source
  targeting the literal `"sfx"` bus applies only to bus-routed plays. Both behaviors unit-pinned. (#32)
- **OpenCode review agent crew.** `.opencode/agents/` gains three subagents modeled on the
  FlatRedBall2 discipline-agent subset:
  `qa` reviews diffs and PRs against AGENTS.md and issues a good or
  blocked verdict at a new plan-phase PR gate before a phase checkbox
  may tick; `refactoring-specialist` refactors test-first and runs
  only the targeted suites a diff touches; `docs-writer` maps
  landed changes to the changelog, skills, docs and README.
  AGENTS.md documents when each is used. Ships untested on purpose:
  agent prompts and documentation only, no production code touched. (#23)
- Every plan checkbox now names its issue (`- [ ] <step> (#N)`), created before work starts, and implementing commits carry a `Refs: #N` footer. `git log --grep '#N'` lists the exact commits behind a box so a change can be reviewed, documented or reverted as a unit. Added matching human/agent issue templates under `.github/ISSUE_TEMPLATE/` and documented the convention in `AGENTS.md`, `CONTRIBUTING.md`, `plan/plan.md`, `design/TODOS.md` and both plan templates. (#24)
- **Plan splitter, the split vNext workspace, and PR-review loop.** `tools/plan_split.py` turns a monolithic markdown plan into `README.md`, `SHARED.md` and one `<slug>/PLAN.md` per part, with 12 stdlib tests under `tools/tests/`. `docs/plans/vnext/` is now in that shape. `AGENTS.md` documents the splitter and the new `/pr-review <number>` OpenCode command, which launches the `qa` agent, verifies blocking findings and records a dated verdict in `docs/plans/vnext/REVIEWS.md` — the first entry covers this PR. Python bytecode is gitignored. (#22)
- SFX voice concurrency limiting. `AudioConfigBuilder.WithVoiceLimit(...)` and
  `WithCueVoiceLimit(...)` author global/per-cue caps, stealing policies (oldest, quietest, priority),
  and assumed voice lifetimes. `SfxManager.PlayDetailed(...)` and `LastPlayResult` report why a cue
  was refused (unknown cue, priority rejection, backend refusal); `Play(...)` keeps its `bool`
  contract. `SfxManager.Update(unscaledDt)` ages reserved voices; a backend refusal releases its slot.
  A dedicated `Duack.Sample.Concurrency` example fires 50 overlapping cues at cap 8 (T key) with
  an on-screen active-voice counter; the existing storyline samples are untouched. Known
  limitation: backends are unchanged, so lifetimes are authored, not observed. Tests pin cap
  boundaries, victim selection, policy overrides, refusal results, and lifetime release. (#38)

### Removed

- **The legacy float playback readback is gone from `IMusicBackend`.** Who notices: anyone
  implementing `IMusicBackend` directly, or reading elapsed/duration as floats. The float pair
  `CurrentTrackElapsedSeconds`/`CurrentTrackDurationSeconds` is removed from the interface,
  `MusicManager`, both shipped backends, and the crossfade sample's view-model; `Position`/
  `Duration` (TimeSpan) and `SupportsSeek`/`Seek` are the one readback, as the track-duration
  skill has taught all along. **What breaks for consumers:** a custom backend implementer
  deletes the two members (the interface no longer demands them); a consumer reading them
  switches to `manager.Position`/`manager.Duration` (see `duack-skills/MIGRATION.md` for the
  old-to-new pair). Removed, not deprecated, per the preview rule (`[Obsolete]` never ships
  during preview). Found by the 2026-11-30 api-reviewer surface audit. No new test ships:
  the removed members were delegating readbacks and every behavior they carried is pinned by
  the `MusicPositionTests` suite against the `TimeSpan` surface; the nine test fakes lose
  boilerplate, not coverage. (#107)
- **The CLI's loudness alias wall and the duplicate loudness record are gone.** Who
  notices: only someone referencing the `DuackCli` tool package's types directly — the
  five alias facade classes (`LoudnessMeter`, `Loudness`, `TrackLoudnessAnalyzer`,
  `AudioLoudness`, `LoudnessComparer`, 110 members), the ~23 in-type aliases on
  `LoudnessAnalyzer` (`Analyze`, `MeasureTrack`, `GetLoudness`, `Compute`, `Rms`, ...),
  and the `LoudnessMeasurement` record. **What breaks for consumers:** nothing that used
  them needs them — the canonical `LoudnessAnalyzer` members (`Measure`, `MeasureAll`,
  `Loudest`, `GainToMatch`, `GainDbToMatch`, `NormalizeFile`, `NormalizeDirectory`)
  are exactly what the `duackcli convert`/`scan`/`normalize` commands and every test
  use; an external caller of an alias swaps the name for its canonical member (one
  rename per call site, listed in `duack-skills/MIGRATION.md`). One operation had up to
  seven public names — 65% of the CLI's public surface was aliases, every rename
  multiplied across seven names, and all of it shipped as IntelliSense. Removed, not
  deprecated, per the preview rule (`[Obsolete]` never ships during preview). Found by
  the 2026-11-30 api-reviewer surface audit; zero production references existed.
  Removal carries no test of its own — the deleted alias-delegation test is replaced
  by nothing, because the canonical members are the same members it delegated to, and
  their behavior is pinned by the remaining `LoudnessAnalyzer` tests. (#106)

### Known Limitations

- **The web (browser) head cannot report a track's duration.** ("KNI" is the web
  backend's engine - Duack's Blazor/WebAssembly adapter stack; if you ship the web sample
  or a Blazor/KNI game, this is your head.) `MusicManager.Duration` reads the
  platform player's `Song.Duration`, and KNI's BlazorGL media stack never populates it: the
  `<audio>` element knows its duration after `loadedmetadata`, but none of the chain surfaces
  it - KNI's JS bootstrap has no `nkMedia.GetDuration`, the `WasmDom.HTMLMediaElement` wrapper
  has no `Duration` property, and `Platforms/Media/Blazor/ConcreteMediaPlayer.cs` never maps a
  duration into the managed `Song` - so the managed readback is zero. A now-playing UI on the
  web head falls back to elapsed-only (the crossfade sample's status line does); desktop reads
  the real clip duration through `IAudioClip.DurationSeconds`. Reported upstream to nkast
  alongside the managed-seek gap. (#76)

### Internal

- **Changelog entries now lead with what a person upgrading needs: what changed, who
  notices, what to do.** The format follows Keep a Changelog's structure - categories
  directly under each version heading, the date only on the heading (assigned at tag time
  by the release workflow) - so the file's "based on Keep a Changelog" header is now true
  of its structure; released sections keep their historical shape. Entries separate
  user-facing changes from contributor/process notes (the latter live under `### Internal`
  in each section), spell out internal shorthand on first use (e.g. the web head's engine),
  carry a migration link for breaking or config changes, and describe fixes by their
  effect. The contract lives in `.opencode/style-guide.md` ("Changelog entries"); `AGENTS.md`'s
  changelog-discipline rule points at it, and the `docs-writer` brief reviews entries
  against it. Unreleased was converted in this change; one mis-filed entry moved from
  Changed to Removed. No library behavior change.
- **CI skips docs-only changes.** `ci.yml`'s `push` and `pull_request` triggers now carry `paths-ignore` for `**.md`, `docs/`, `plan/`, `duack-skills/` and `.opencode/` — every file under those paths is markdown (verified), so the dotnet build/test run only fires when something code-level changes. The release and Pages workflows keep their tag/dispatch triggers. Caveat: a docs-only PR no longer reports the `build-and-test` check, so that check must not be a required status check for docs-only merges. (#62)

- **Breaking preview changes now answer for themselves, and a UX style contract governs the
  consumer-facing surfaces.** `AGENTS.md` states the preview-breaking rule (additive changes
  first; a breaking change needs an additive-first justification, a changelog "preview breaking"
  entry with a "What breaks for consumers" paragraph, matching `duack-skills/` updates, and one
  entry per breaking surface so each stays an independent revert unit), and the plan workspace's
  old statement points at it. `.opencode/style-guide.md` carries the UX laws no other rule owns — four
  entries (Paradox of the Active User, cognitive load/chunking, Miller's Law,
  Von Restorff Effect), each as law, one-line Duack rule, and lawsofux.com
  citation, plus the add-on trigger: a new law joins only on a real incident,
  recorded as an ADR. Laws another rule already owns (Jakob's Law, Postel's Law,
  the Peak-End Rule) stay as one-line pointers in the `design/ux-law-mapping.md`
  backlog note, and the `docs-writer` brief cites the guide as its style contract
  instead of restating the laws. Docs-only change; no library behavior moved. (#81)

- **The changelog regains its 0.1.0-preview.5 section, and the version bookkeeping
  matches the release flow again.** 0.1.0-preview.5 shipped 2026-11-01 (tag
  `v0.1.0-preview.5`), but its changelog section was never created: everything since
  0.1.0-preview.4 kept gathering under `## [Unreleased]` while the package `Version`
  stayed at preview.5. The entries dated 2026-11-01 and earlier now sit under
  `## [0.1.0-preview.5] - 2026-11-01` (dated from the release tag); the newer changes
  stay under `## [Unreleased]`, which the release workflow promotes into the tagged
  version's dated section on publish (`.github/workflows/release.yml`, "Promote
  Unreleased changelog into a versioned section"). The package `Version` in
  `Directory.Build.props` stays at `0.1.0-preview.5` until the release - the bump
  belongs to the release-prep commit (the `release.yml` packed-version check reads it
  at tag time, the way PR #20 prepared preview.5); the skills' `metadata.duack` stamps
  stay at `0.1.0-preview.5` with it, and the release-day refresh covers all 15,
  including the four skills added after preview.5 shipped (`buses`, `concurrency`,
  `mix-states`, `spatial` - they did not exist in the .5 package, so their samples
  verify against the release that first ships them). The migration notes now count
  breaking changes from the actually-shipped preview.5. (#90)

- **Public API surface now gets its own reviewer, contested decisions get a command, and
  `qa` gets a security section.** `.opencode/agents/api-reviewer.md` joins as a fourth
  read-only, edit-denied subagent reviewing any diff that touches `public` surface in
  `src/Duack` or the adapters: breaking-change audit against the preview-breaking rule,
  naming and overload consistency with the builder surface, AOT/source-generated
  constraints for the web head, XML doc completeness on new public members, matching
  `duack-skills/` changelog line, and trust-boundary flagging for input that outlives the
  caller's trust. `.opencode/commands/decision.md` (`/decision`) routes contested decision
  authoring into the plan workspace with a reality-test classification first (would perfect
  documentation prevent this failure, or is the API the problem?) and an auto-approve
  pre-filter (unambiguous placements skip the record). `qa`'s brief gains the untrusted-input
  checklist (crafted-playlist collection growth, CLI path traversal, stream disposal on
  malformed input, Postel's trust-boundary wording). `AGENTS.md`'s agent list covers all four
  subagents and both commands with their launch conditions; no brief restates an `AGENTS.md`
  rule. Docs-only change; no library behavior moved. (#85)

- **The plan workspace now checks its own hygiene, mechanically.** `tools/plan_check.py` gains
  three checks with stdlib regression tests under `tools/tests/`: a plan part whose boxes
  are all ticked can no longer read "in progress" in the plan index (the drift the
  2026-11-22 review caught), a `design/TODOS.md` item naming an issue whose plan checkbox is
  ticked is flagged
  (done items are deleted, not kept), and consumer-facing prose (README, skills, changelog)
  can no longer use the plan workspace's working vocabulary — the jargon and naming rules the
  reviewer enforced by eye are now a script. A `docs-check` CI workflow runs the workspace
  checks on docs-path changes (including `design/` and the Python tooling under `tools/`), and the dotnet CI
  now ignores only the Python tools (`tools/*.py`, `tools/tests/**`) so Python-only changes
  stop launching it while the C# CLI under `tools/DuackCli` keeps its dotnet CI. The one-time hygiene
  pass: the workspace-kit template sentence is gone from `design/deferred.md`, all five landed
  `design/TODOS.md` items are deleted with the verification recorded (issues #25–#29, closed
  with PR #22's findings), six planning-jargon hits in the changelog and one in the spatial
  skill are reworded, and `plan/_templates/phase.md` gains the adopted "Do not load" and
  "Check" stage-contract patterns, cited in `AGENTS.md`'s provenance section. (#87)

- **The working contract has one rule source (`AGENTS.md`) and one human entry
  (`CONTRIBUTING.md`).** CONTRIBUTING.md keeps the contributor experience (routes, PR
  expectations, build commands, license) and points at `AGENTS.md` for every rule a reviewer
  enforces; the duplicated TDD, commit, and naming rule statements are gone, the circular
  commit-reference is fixed (AGENTS.md owns the convention), the "context, not Scene" API-term
  rule moved into `AGENTS.md`'s architectural rules, and a citations rule lands there too:
  issue number as the cross-artifact key, repo-relative link as the durable record, no
  hardcoded forge URLs in planning docs. AI-assisted contributors get a pointer at the
  working briefs so their tool works from the same contract the reviewers use. The stale
  `audio-config.json`/`legacy/pre-refactor` compatibility sentences are trimmed from AGENTS.md
  (the code-first rule and the active-JSON list stay), a post-merge cleanup rule lands there
  (the per-phase git worktree is deleted after its PR merges, the way the branch is), and
  "one change per PR" moves into the commit conventions so the reviewer's constraint source
  owns it. (#79)

## [0.1.0-preview.5] - 2026-11-01

### Fixed

#### 2026-10-28
- **Web player settings now propagate a storage rejection.** `WebPlayerSettingsStore.Save`
  previously returned success whenever `IKeyValueStorage.Set` returned normally, even when the
  storage adapter explicitly returned `false`; the settings UI could therefore report "Saved!"
  although the new values were not persisted. A regression test now covers this path. (#9)
- **Added an HTML/Blazor control overlay to the Crossfade sample.** The overlay now mirrors the
  former two-column player layout with track list, previous/play/next controls, status, meter,
  crossfade toggle, and 4s/8s/12s/16s presets. All actions invoke the running C# `Game1` and
  Duack `MusicManager`; the canvas and browser/KNI audio path remain unchanged. No separate audio
  behavior test was added because this is a thin UI event bridge; existing `MusicManager` tests
  cover the delegated transition behavior. (#3)
- **Removed the legacy Crossfade canvas UI and static HTML legend.** The Blazor overlay is now the
  only visible control surface, avoiding duplicate track panels and conflicting mouse hit areas. (#3)
- **Made the Crossfade transition meter live.** It now reads transition phase, source/target tracks,
  elapsed seconds, total duration, and progress from `MusicManager` through C#; no browser audio
  timing or vanilla-JavaScript fade logic is involved. (#3)
- **Fixed the Crossfade sample's duration presets.** Per-track `FadeInSeconds = 0.4f`
  accidentally overrode `MusicManager`'s configured crossfade duration, making the 4s/8s/12s/16s
  controls switch tracks after only 0.4 seconds. Removing those per-track overrides restores the
  configured transition durations. (#2)
- **GitHub Pages now deploys the actual Blazor/KNI Crossfade sample at
  `/crossfade-demo/`.** The workflow previously published only the Story sample, so the
  documented Crossfade route was missing and the `.html` link opened the separate standalone
  vanilla-JavaScript showcase instead. The Blazor sample is now published as its own directory,
  preserving the configured 4s/8s/12s/16s Duack crossfade controls. (#3)
- **Renamed `AudioLibrary.SfxManageryName` to `AudioLibrary.SfxDirectoryName`.** The
  director→manager rename pass had accidentally rewritten the `SfxDirectoryName` constant
  (no "Director" substring intended) into `SfxManageryName`. Value (`"SFX"`) and behavior
  unchanged; the public constant now has the intended name. Any consumer referencing the
  misspelled name must update to `SfxDirectoryName`. Pins:
  `Convention_directory_constants_have_the_intended_names`. (#2)

### Removed

- **Removed authored `audio-config.json` compatibility from master.** `AudioConfigJson`,
  playlist embedding, build-only track metadata, CLI `init`/`validate`/`--config` compatibility,
  and their scaffolding/validation tests are gone from the active codebase. The prior
  implementation remains available on `legacy/pre-refactor`; active configuration is authored
  with `AudioConfigBuilder` and `PlaylistConfigBuilder`. Standalone playlist, audio-manifest,
  and player-settings JSON remain supported because current CLI and runtime flows use them.
  Who is affected: anyone loading an `audio-config.json` or calling the removed `AudioConfigJson`
  / CLI `init`/`validate`/`--config` surface; configuration is authored in C# via
  `AudioConfigBuilder`/`PlaylistConfigBuilder` instead (the prior implementation remains on
  `legacy/pre-refactor`). (#10)
- **README adds a browser/WASM gotcha for copied Duack skills.** If a project targets the
  browser, keep the audio flow in Duack's C# API and adapters instead of re-implementing it in
  vanilla HTML/JS or raw browser audio code. Desktop builds are already C# and do not involve
  HTML/JS. (#4)
- **README clarifies the CLI is desktop-only build-time tooling**, not a runtime dependency:
  it runs on the dev machine and never ships to the browser; the web head reads the checked-in
  `audio-manifest.json`. README also notes that files the loader cannot open are reported (scan
  warnings + runtime `[Audio] Could not load ...` lines) rather than failing silently, adds a
  compact five-line config sample, an autoplay/user-gesture note, a "who adopts first"
  (MonoGame, then FlatRedBall2) answer, and an old-way-vs-new-way crossfade table. (#4)
- **Web sample README brought up to date**: it now documents `WebAudioSfxBackend` for
  overlapping one-shot cues instead of the obsolete "no sfx backend" note. (#4)
- **README gains a Samples table** with a Play column linking to the GitHub Pages live demo. (#4)
- **Web sample gains a live crossfade toggle.** Press `C` to flip `CrossfadeSeconds` between
  the authored value and 0 (instant hard cut); a corner indicator shows green (ramp) / red
  (hard cut). README points at it. (#3)
- **New `samples/Duack.Sample.Crossfade`** minimal showcase: click tracks or press 1/2/3/Space,
  click preset buttons for crossfade duration (4s/8s/12s/16s), toggle crossfade on/off.
  Config mirrors `WithCrossfadeSeconds` usage. (#3)
- **Crossfade demo UX clarified.** The player now presents a guided choose-track/play flow,
  labeled transport actions, larger touch targets, clearer transition and playback feedback,
  visible keyboard guidance, and an expandable explanation of the desktop and web transition
  paths. The UI remains a sample-only Blazor surface over Duack's C# API. (#3)
- **Added `crossfade-demo.html`** standalone WebAudio page (slider + play buttons) under the
  web sample's wwwroot for a lightweight feature showcase. (#3)

### Added

#### 2026-11-01
- Added a separate `.github/workflows/release-cli.yml` that publishes `DuackCli` as its own optional NuGet .NET tool (triggered by `cli-v*` tags), plus a README install note and CLI skill install instructions. (#11)

#### 2026-10-29
- Player-settings diagnostics are now silent by default and opt-in via an injectable `IPlayerSettingsDiagnostics` sink (`PlayerSettings.Diagnostics`); consumers enable them by assigning `ConsolePlayerSettingsDiagnostics` or a custom sink. Web store read/save failure messages route through the sink. Removed the per-play `"[WebAudioSfxBackend] Playing ..."` success log line.

#### 2026-10-29
- Clarified docs that "configuration-driven" means ducking/crossfades/playlists/volumes are driven by config objects authored in C# via `AudioConfigBuilder`/`PlaylistConfigBuilder`. Updated README and audio-core/crossfade skill docs to remove the apparent "config-driven (code-only)" contradiction.

#### 2026-10-31
- `MusicManager.CurrentTrackElapsedSeconds` reports elapsed playback time for the current track on both backends; `CurrentTrackDurationSeconds` is nullable for consumer-provided resolvers.

#### 2026-10-28
- **GitHub Pages workflow for the web sample.** New `.github/workflows/pages.yml` builds and
  publishes `samples/Duack.Sample.Web` (WASM workload) to GitHub Pages on push to `master` or
  manual dispatch, so the crossfade + ducking demo is viewable in a browser without a local
  build. Autoplay requires a click ("Start story") — documented up front. (#3)
- Added MusicManager transition telemetry: IsTransitioning, elapsed/duration seconds, and source/target track names for UI, diagnostics, and progress indicators.

#### 2026-10-29
- **`MusicManager` no longer reports a stale fade-out duration in transition telemetry on
  non-overlapping (web/KNI) backends.** `TransitionDurationSeconds` is `_fadeOutDuration +
  _transitionDuration` there, but the two standalone fade-in paths (first play with no track
  playing, and a `Repeat=Track` restart after a completed crossfade) never reset
  `_fadeOutDuration`, so first play reported `8.2s` instead of `8s` and a repeat-track
  fade-in reported `12s` (progress started at ~33%). Both paths now set `_fadeOutDuration = 0f`,
  matching the overlap backend. Regression tests:
  `Non_overlap_first_play_reports_only_the_fade_in_duration`,
  `Non_overlap_repeat_track_fade_in_does_not_inherit_the_previous_fade_out`.
  Also made `MusicTransitionSequencer.Advance` consume a delta across phase boundaries so a
  single large `Update()` can complete a multi-phase transition. (#7)

## [0.1.0-preview.4] - 2026-10-26

### Added
- **NVorbis `TotalSamples` underestimation pitfall documented.** The adapters skill now documents
  that `VorbisReader.TotalSamples` can underestimate decoded samples (VBR streams), causing
  `IndexOutOfRangeException` in decoders that pre-allocate from the reported total. `OggPcmWav.Decode`
  handles this by adding slack and growing on demand. Any custom decoder must do the same.
- **Release process documented.** `CONTRIBUTING.md` now has a "Releasing a new version" section
  with the full checklist (version bump, changelog, tag, push, verify). Added `tools/release.ps1`
  helper script with dry-run support.

### Changed
- **Music-related test files renamed for consistency.** `MusicDirectorTests` ��' `MusicManagerTests`,
  `MusicDirectorPlayResetTests` ��' `MusicManagerPlayResetTests`, `SfxDirectorTests` ��'
  `SfxManagerTests`, `MusicManagerFadeTests` (was `MusicManagerFadeTests`). Test bodies updated to
  use `MusicManager` naming. No production behavior changed.

#### 2026-10-26

- **Clip-based music/SFX backends moved to core.** `SoundEffectMusicBackend` and
  `SoundEffectSfxBackend` (along with the `IAudioInstance` / `IAudioClip` / `IAudioClipLibrary`
  seams) moved from `Duack.MonoGame` into `Duack` core. Both are pure BCL now and work against
  any `IAudioClipLibrary` implementation — desktop (SoundEffect) or web (WebAudio) — so a KNI
  desktop build can use the overlap crossfade path instead of `MediaPlayerMusicBackend`. The
  `SoundEffectClipLibrary` / `SoundEffectAudioClip` bindings stay in `Duack.MonoGame`. Adapters
  reference the moved types via the nested `Duack` namespace, so existing code keeps compiling.

#### 2026-10-25

- **JSON wire-format tests now live with the core suite.** `AudioConfigTests`,
  `PlaylistJsonTests`, and the config schema-version pins moved from the removed
  `tests/Duack.Config.Tests` project into `tests/Duack.Tests/JsonRoundTrip`. No production
  behavior changed; the tests still use only `src/Duack`.
- **README now documents the benefits over the built-in MonoGame/XNA audio path.** A comparison
  table covers crossfade/playlists, buses, ducking, cue variation, settings persistence,
  desktop/web parity, tooling, dependency footprint, and authoring. It also states what Duack
  deliberately does not do (editor/GUI, FMOD/Wwise replacement, playback engine).
- **Standardized the preview description on "code-first".** AGENTS.md, the audio-core skill, and
  the core JSON comments no longer say "code-only", which incorrectly implied the core has no
  JSON code. The JSON layer remains part of the core for tooling and persistence.
- **Per-user player-settings folder is no longer named after a consumer.**
  `FilePlayerSettingsStore.DefaultRootDirectory()` now uses the host application's entry-assembly
  name (`%APPDATA%\<assembly>` on Windows, `~/.config/<assembly>` elsewhere) and falls back to
  `Duack` when no entry assembly is available. Games that relied on the previous hardcoded folder
  must pass their existing root explicitly. Pinned by
  `FilePlayerSettingsStore_default_root_uses_the_host_application_name`.
- **Browser settings key is no longer consumer-specific.** `WebPlayerSettingsStore.DefaultKey`
  changed to `duack:playerAudioSettings`. Existing web builds that relied on the old default
  should pass their previous key to the constructor (or accept a one-time settings reset); the
  key remains overridable. Pinned by
  `WebPlayerSettingsStoreTests.Key_is_namespaced_so_it_cannot_collide_with_other_saved_data`.
- **Docs, comments, and internal notes are consumer-agnostic.** Removed the remaining
  consumer-project names from AGENTS/CONTRIBUTING, skills, tooling and sample comments, test
  comments, and the audit log. The only remaining upstream name is the required audio-attribution
  link in `samples/AUDIO_ATTRIBUTIONS.md`; supported-engine references (MonoGame/KNI/FlatRedBall2/
  FNA) are unchanged. The test comment that framed a duck-source reload around a hot-reload
  scenario was removed until a host needs that guidance.

#### 2026-10-26

- **Player settings documentation no longer describes the authored configuration as a shipped
  `audio-config.json` file.** Player preferences remain outside authored content and now refer to
  the code-first configuration surface.

### Fixed

#### 2026-10-25

- **`duackcli` help no longer advertises the retired `duack` command.** The usage banner and
  user-facing `[duack]` status prefixes now say `duackcli`, matching the packaged
  `ToolCommandName`. Pinned by `CliTests.No_arguments_prints_usage_and_fails` and
  `CliTests.Init_writes_a_config_next_to_the_content`.

### Deprecated

#### 2026-10-26

- **The legacy `audio-config.json` workflow is deprecated.** `AudioConfigJson`, the build-only
  `Tracks`/`ExtensionData` members, playlist embedding, and the CLI's `init`, `validate`,
  `convert --config`, and `normalize --config`/`--write-config` paths now emit deprecation guidance
  pointing to `legacy/pre-refactor`. Active authoring uses `AudioConfigBuilder` and
  `PlaylistConfigBuilder`; `duackcli convert` accepts standalone playlists or explicit `--all`,
  while `duackcli scan` and `normalize` remain available. Existing JSON APIs remain present as
  obsolete compatibility symbols and are covered by the round-trip tests.

### Removed

#### 2026-10-25

- **Removed the last references to the deleted `Duack.Config` project.** The sample projects
  still pointed at `src/Duack.Config/Duack.Config.csproj`, which produced MSB9008 warnings and
  made the build depend on a project that no longer exists. The JSON layer already lives in
  `src/Duack` (`AudioConfigJson`, `PlaylistJson`, `AudioConfigBuilderJsonExtensions`), so those
  references were dropped and the comments/docs/skills now point at the core. No runtime
  behavior changed. The previous separate-package layout remains on `legacy/pre-refactor` if a
  concrete JSON use case later justifies bringing it back.

### Security
