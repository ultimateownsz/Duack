# Deferred ideas

Every idea considered but not built, with the condition under which it
reopens. A "no" is not forever, but the reopen trigger is a real issue,
never a hypothetical. Do not re-propose an entry here without either
matching its reopening condition or bringing a real issue. When a real
issue matches a condition, the idea moves out of the register into
plan/ as an initiative, and the entry is replaced by a line pointing at
the plan folder.

Format:

    ### <idea>
    - What: <one line>
    - Why not built: <one line>
    - Reopens when: <concrete issue/repro/user report> | "never" (say why)


### Native audio backends (desktop)
- What: bypass SoundEffectInstance with a native (e.g. miniaudio)
  backend.
- Why not built: MonoGame backend covers current needs; adds a native
  dependency per platform for no reported pain yet.
- Reopens when: a real game hits a SoundEffectInstance limitation
  (voice count, per-voice routing) with a reproduction.

### Gapless looping on web (KNI/WASM)
- What: seamless track loops via WebAudio scheduling instead of
  MediaPlayer-based looping.
- Why not built: browser loop gap is real but unmeasured on current KNI.
- Reopens when: someone reports an audible gap with the track and
  browser that produce it. Until measured, an experiment belongs in
  design/experiments/ before this becomes an initiative.

### Startup validation of string name references (buses, duck targets, contexts, playlists)
- What: an eager, additive validation pass that cross-checks declared string references —
  duck source `Target`s against the bus table and registered sources, bus names referenced
  in plays, music context names — and fails fast on the first run instead of relying on
  play-time events or silent no-ops.
- Why not built: no reported bite yet. The play-time reports (`BusFellBack`,
  `ZeroEffectiveGain`) cover the hottest surface (buses), and userland constants close the
  rest at the call site. The typed-ref alternative (readonly struct end-to-end) was
  evaluated and rejected: it only helps if strings stop compiling everywhere at once, costs
  a custom JSON converter per wrapped name in the source-generated contexts, and
  `default(...)` bypasses constructor validation anyway (qa-verified Nov 22, 2026, evidence
  in issue #31's comment thread / slice C review).
- Reopens when: a user reports a typo-caused silent failure on any surface that never
  reports at play time (unknown context silently at scale 1, `SetDuck`/`BeginDuck`/`EndDuck`
  on an unregistered source, `DuckSourceConfig.Target` naming a never-declared bus, a
  hand-authored `PlaylistTrack.Name` naming a track the library never found, or
  `Play` naming a playlist that only exists misspelled), or
  when slice E's named mix states add more cross-referencing string surfaces that make the
  silent paths materially likelier.

### Context → playlist routing with context-filtered track selection
- What: a context → playlist name table authored on the mix config
  (`WithContextPlaylist(contextName, playlistName)` storage on
  `MusicConfig`), a `MusicManager.PlayForContext(contextName)` call that
  resolves it, and an `onlyContextTracks` option so a playlist draws
  only tracks whose `PlaylistTrack.Context` matches the active context
  (bag-shuffle cycle accounting counts drawn tracks, not all).
- Why not built: the consumer mapping layer (map/trigger/faint checks in
  the game choosing `manager.Play(...)`) covers the need today, and the
  names/semantics were only just settled (docs-writer pass Nov 26,
  2026); also entangled with per-track repeat (issue #53), which should
  land first or together so single-track routed playlists are
  first-class.
- Reopens when: a real game reports the hand-built mapping layer or the
  same-track-plays-regardless selection hole biting in practice (a
  Pokemon-style map/battle/hospital flow with a shared playlist is the
  canonical repro), or when issue #53 lands and leaves the routing
  still hand-rolled in a sample or game.

### Post-1.0 deprecation policy
- What: adopt `[Obsolete]` with a stated removal version as the standard
  breaking-change instrument.
- Why not built: in preview, the whole API is blanket-deprecated; the
  compiler instrument adds nothing until there are users to warn.
- Reopens when: the first 1.0 release is scheduled.

### Small playable sample games
- What: replace the scripted storyline samples as the showcase with small
  games users can play and tweak in one sitting — the crossfade demo's
  "play with the knobs" shape, but game-like, covering playlist,
  crossfade, ducking and SFX variation together.
- Why not built: the storyline samples (desktop + web) exist and carry
  sample tests, but they demonstrate features rather than showcase the
  library well; the showcase game-sample needs a design the maintainer
  wants to think through, not rush before the next preview.
- Reopens when: 0.1.0-preview.6 ships and the game-sample idea is
  proposed (a real issue with the sample's scope and the features it
  showcases). The storyline csprojs stay in the tree meanwhile — their
  code is the refactor source for whatever replaces them.

### Web gamepad validation (browser head)
- What: a positive run of the gamepad spike - a real button press
  reaching the game loop on the KNI web head.
- Why not built: the paired probes split the gap by browser (evidence on
  #160, `design/experiments/05-gamepad-web.md`) - Firefox sees only a
  driver-level virtual XInput pad whose button bits stay all-zero, and
  Chromium sees the real pad's bits fine but KNI's gamepad strategy
  never connects there at all.
- Reopens when: KNI's Blazor gamepad strategy connects in a
  Chromium-based browser (upstream report or fix with the paired log) -
  rerun the spike in Chromium, expect green.

### Isometric dungeon maps (Tiled)
- What: a portfolio sample whose dungeon map renders isometrically.
- Why not built: the map format decision for the dungeon samples is
  LDtk (`design/experiments/09-ldtk-orthogonal-maps.md`), and MonoGame
  Extended's LDtk support is orthogonal-only; every planned sample
  (hoarde survivor, MGS-style stealth, Tetris-like shooter) is
  top-down orthogonal, so isometric has no consumer.
- Reopens when: a sample actually wants an isometric look - that
  re-opens the Tiled question (Extended's Tiled support covers
  isometric/staggered/hexagonal) and needs its own experiment doc
  before adoption.
- Reopens when: the upstream KNI fix lands (constructor enumeration
  loop + lazy subscribe in `Platforms/Input/.Blazor/ConcreteGamePad.cs`;
  report filed as kniEngine/kni#2787, drafted from the #160 evidence).
  Sample-side, the reopen condition was
  already met by #179's workaround (synthetic `gamepadconnected`
  re-dispatch), verified in Chromium by the maintainer (#165 evidence):
  the workaround is deleted, not adapted, once the upstream fix lands
  and a Chromium rerun of the spike stays green without it.

### Opus content for the web head
- What: author web tracks (and optionally SFX) as Opus instead of Vorbis -
  passing `.opus` to `MediaPlayerMusicBackend` (the extension is already a
  constructor parameter) and letting the browser decode, plus CLI support to
  encode Opus at build time.
- Why not built: the playback side is nearly free (the web head's music path
  hands a URL to the browser, which decodes Ogg-Opus natively in
  Chrome/Firefox/Edge), but no game has asked for it and Safari does not decode
  Ogg-Opus (Opus only in CAF), so adopting it narrows the browser matrix for a
  quality win nobody has reported needing; the CLI would also gain its first
  Opus encoder dependency.
- Reopens when: a real web game reports Vorbis size/quality pain (or names
  Opus as a requirement) with its target browser matrix stated - Safari
  coverage decides between Ogg-Opus content and a JS-side decode fallback.

### Runtime codec consistency across adapters
- What: one codec-resolution contract owned by the core (candidate extension
  order, per-adapter capability query, a reported fallback on the
  `BusFellBack` pattern) so both heads resolve the same cue names and report
  the same misses, with each adapter implementing decode with its own decoder
  (NVorbis on desktop, the browser on web).
- Why not built: the pure-BCL rule bars decoder packages from `src/Duack`
  (a from-scratch managed Vorbis/Opus decoder is a maintenance mountain), and
  the policy the contract would own today lives in one adapter
  (`SoundEffectClipLibrary`'s ogg-first candidate order) with no reported
  cross-head divergence; promoting it to a core contract is a preview-additive
  API shaped by no consumer yet.
- Reopens when: a real game ships both heads and reports divergent behavior
  (a cue that plays on one head but not the other, or per-head content trees
  forced by extension conventions) - the contract is designed against that
  repro, not against symmetry for its own sake.

### Typed audio assets (music vs SFX vs spatial) with authored metadata
- Moved: now plan/08-embedded-track-marks (issues #202-#205) - the duration
  heuristic stays a warning and the embedded RIFF LIST/INFO tag is the single
  authoritative track mark. The broader generic property model stays deferred
  below.

### CI compile of the current web sample head
- Landed as phase-02 of `plan/09-raw-asset-loading` (the per-sample layout,
  #240): the explicit CI build step compiles each per-sample web head by path
  (#229, #247), and both checked-in manifests are schema 2. This entry stays
  as the history of the #231 revert and its reason; the work lives in the
  phase folder.

### Load-time gain from manifest measurements (normalize stops rewriting WAVs)
- What: `duackcli normalize` measures and writes per-track gain into
  `audio-manifest.json` instead of rewriting WAVs; the library applies the
  gain at load time in both heads. Masters stay pristine, normalize becomes
  idempotent, and the loudness numbers live in a checked-in diffable file.
- Why not built: a feature decision with runtime surface - it needs a manifest
  schema bump plus load-time gain in both the desktop and KNI web heads, and
  the tag-stripping bug (#241) has a real fix without new API: the in-place
  data-chunk rewrite reusing the `RoleTagWriter` chunk walk. The structural
  alternative earns its place through the plan, not on the back of a bug fix
  (analysis on #241).
- Reopens when: a real game or the samples pipeline reports wanting pristine
  masters or idempotent normalize (measured gains in the manifest), or when
  the #241 rewriter lands and a consumer asks for the end state.

### Generic audio-asset property model (extensible <T> properties, presets, .Duack container)
- What: an extensible per-asset property surface beyond the single track mark,
  preset generation, and a future .Duack container holding the same data.
- Why not built: the concrete reported gap (a track misfiled into SFX with no
  signal) is solved by the warning plus the embedded mark; the generic
  surface is shaped by no consumer yet.
- Reopens when: a real consumer asks to author asset properties beyond the
  track mark that the CLI, a config builder, or a preset generator should read.

### User's own tracks in the live crossfade demo (web drag-and-drop)
- What: the crossfade web head (the live Pages demo) accepts audio files
  dragged in by the user, builds a runtime library from them, and crossfades
  between the user's own tracks - the demo becomes a playground for what a
  crossfade does to music you actually know. The desktop head stays on the
  checked-in sources: a consumer swapping files at the source is the desktop
  flow.
- Why not built: sample-experience work that comes after the restructure
  (D21's redesign), and it carries real unknowns worth an experiment doc -
  which formats the KNI backend can decode from in-memory user files (the
  web head today loads OGG through the checked-in manifest), how a runtime
  library is injected beside the manifest scan, and what the autoplay policy
  does for user-gesture-initinated file loads.
- Reopens when: the crossfade sample-quality redesign starts (per D21), or a
  live-demo user asks for it; open the experiment doc first (feasibility:
  can the KNI web backend play user-provided in-memory tracks end to end?).

### Audio-settings persistence wired into the samples
- What: the samples use the existing player-settings stack - the web heads
  load/save `PlayerAudioSettings` through `WebPlayerSettingsStore` +
  Duack.KNI's `LocalStorageKeyValueStorage` (browser localStorage), the
  desktop heads through `FilePlayerSettingsStore` (a visible local JSON file)
  - so a visitor's volume (and later settings) survive a reload, with the
  volume slider in the crossfade demo as the first wired control.
- Why not built: the API is shipped and tested in the core but no sample uses
  it - the current samples are engine-behavior demos, not a player-facing
  shell, so persistence has nothing to remember yet; wiring it onto samples
  that the sample-quality redesign will rebuild is throwaway surface.
- Reopens when: the crossfade sample-quality redesign starts (per D21, beside
  the drag-and-drop user-tracks experiment), or a live-demo user reports
  losing their volume between visits.
### .seqj sequences as a raw-asset kind + headless animation authoring (aecli)
- What: a `Sequence` raw-asset kind for `.seqj` (a sequence composes animation
  chains across tracks - the playlist to the chain's track, per D11), plus the
  AnimationEditor's `aecli` as a headless samples-pipeline tool in the role
  `duackcli` plays for audio: a CI `check` gate on committed animation files,
  `describe`/`render --gif` for docs, and scripted edits via `--ops` without the
  editor open (downloaded release binary, not an FRB2 checkout).
- Why not built: no sample ships an animation asset yet - the contract's
  Animation kind (`.achj` then `.achx`, D11) has no consumer to resolve for,
  and a sequence kind plus a new external tool dependency are both shaped by
  that same missing consumer; the aecli surface (formats, ops, exit codes) is
  documented in the skill and stable to adopt when the trigger hits.
- Reopens when: a sample actually loads an animation through the contract
  (the sample-quality redesign's game samples are the likely first consumer) -
  the sequence kind opens only when one consumes a `.seqj`, and the aecli
  pipeline opens with the first committed animation asset worth gating.
  Upstream thread: vchelaru/FlatRedBall2#2327 asks the AE/aecli to
  support LDtk tile animations like `.tsx` (the dungeon samples'
  tileset decision, experiment 09) - filed by the maintainer
  2026-12-21.

- Which non-audio data should samples persist next to the audio pair (progress bits,
  gameplay toggles beyond the crossfade one, per-sample preferences)? The CallerValues
  table and the store's property suite (exp 12, #237) make any shape carryable and
  testable; what's missing is a consumer that actually needs it.
- Reopens when: a sample has a concrete value worth persisting across platforms - the
  sample-quality redesign's game samples are the likely first consumer. The store, the
  persistence wiring pattern (snapshot-trio change-driven saves) and the tooltip UX are
  all shipped in the crossfade samples for reuse.

### Multi-track stem layers (one track, several synchronized audio layers)
- What: author a playlist track as N sample-aligned stem layers whose
  volumes fade independently at runtime (vertical remixing) on both
  heads - the feature requested in #303.
- Why not built: the single-active-track model is the shipped
  architecture and feasibility is unproven (aligned loops on the
  single-instance web head, per-layer fade cleanliness, decoded-stem
  memory), so an experiment gates any API shape:
  `design/experiments/17-multitrack-stems.md`, code on
  `exp/multitrack-stems`.
- Reopens when: experiment 17 ends Adopted - the stems play aligned on
  both heads with clean per-layer fades and the maintainer's listening
  verdict is positive; the feature then moves out of this register into
  `plan/` as an initiative tracking #303.

### MonoGame.Extended for sample game-feel layers
- What: use MonoGame.Extended (KNI.Extended on the web heads) for
  gameplay-flavored sample features - camera (shake/lookahead),
  particles, tweening, screen transitions - instead of hand-rolling
  them per sample.
- Why not built: the existing samples are dual-purpose - they demo
  Duack AND prove Duack's own contracts headlessly (raw-asset loading
  without the pipeline, the BmFont HUD text, the two-directory
  convention, all pinned by tests). Extended's loaders would replace
  the very code those samples exist to exercise. The samples that
  would benefit (dungeon game-feel: camera shake, particles,
  squash-and-stretch) live on an unmerged branch.
- Scope guard: never src/Duack (pure BCL) and never the adapter
  packages (thin backend glue only); samples only, per feature, each
  through the experiment protocol.
- Reopens when: a gameplay sample needs a feature Extended already
  ships. First experiment question: does KNI.Extended initialize,
  render, and survive AOT/trimming inside the Blazor WASM head at
  all? Adoption only on a positive experiment verdict.
  render, and survive AOT/trimming inside the Blazor WASM head at
  all? Adoption only on a positive experiment verdict.

### Parallel music groups (multiple MusicManager pipelines)
- What: per-group music programs, each with its own playlist,
  crossfade and bus volume - a diegetic source playing alongside the
  score.
- Why not built: no consumer needs two musics audible at once; mix
  states, user buses and the sfx path cover every layered case shipped
  so far, and the current manager is the smallest model that is not a
  dead end (a group/voice layer stays additive on top). Cost to note:
  each per-group voice must replicate #302's wire-in-constructor,
  unwire-on-dispose contract for its own backend and playlist
  controller.
- Reopens when: a real game needs two music programs audible
  simultaneously on the desktop head (an in-world music source plus
  the score), and the web head's one-audible-group fallback rule is
  decided in the same breath.

### Per-bus player settings
- What: PlayerAudioSettings generalized to bus-keyed volumes, so a
  settings overlay persists a slider for any bus (ambience, ui), not
  just the master/music/sfx trio.
- Why not built: portfolio caveat C6 records the pair-only store as
  deliberate; today's escape is the CallerValues bag, which loses the
  layering, Sanitize and round-trip guarantees. SchemaVersion already
  anticipates the shape (an absent field is the old shape, a valid
  subset).
- Reopens when: a consumer asks to put a user-bus slider in their
  settings overlay.

### Dynamic-mix intensity (player-scaled state factors)
- What: a 0..1 player preference scaling every mix state's bus factors
  toward 1 in the ApplyOverrides effective clone - the "reduce dynamic
  mix" accessibility setting; MixStateManager keeps easing toward the
  player-scaled targets unchanged.
- Why not built: no player or consumer report of the authored dips
  being unwanted; states are authored config (ADR-10), and the
  preference layer is small but unbuilt.
- Reopens when: a player or consumer asks to tone down or disable
  dynamic mix dips - the same shape of ask that produced #171.

### Multi-voice web music backend (past the single MediaPlayer)
- What: web music through more than the one platform MediaPlayer - N
  audio elements with per-source WebAudio gain nodes, or WebAudio
  buffers under a decode-ahead policy - so two music tracks can sound
  at once and the web head gains true overlap crossfades.
- Why not built: the MediaPlayer singleton covers every shipped need;
  the routes are sketched but unbuilt, and the buffer route costs WASM
  heap (a three-minute stereo track decodes to roughly 60 MB).
- Reopens when: parallel music groups (this register) reopen with a
  web-parity demand, or a consumer reports the one-audible-music
  constraint blocking a real game. Must land before or with groups,
  never after; shares its WebAudio scheduling goal with the gapless
  looping entry above.

### A dedicated spatial-audio sample
- What: a sample owning positional audio end to end - panning
  saturation, distance falloff, the centered-versus-positional
  contrast - beyond the stealth room's panned footsteps.
- Why not built: the portfolio's stealth room already owns spatial
  panned footsteps as part of its topic; a dedicated sample would
  duplicate it with no consumer driving the depth.
- Reopens when: a consumer's spatial need outgrows the stealth room's
  coverage, or a real project reports the feature unteachable from it;
  the web head's per-voice panning parity is checked before the sample
  is specced.

### Dialog system in the dungeon sample
- What: the story sample's dialog presentation (per-line dialog sfx, the
  spoken-line UI) carried into the dungeon as story/narrative content.
- Why not built: the dungeon is a wave-field crawler; no narrative layer
  exists in its loop, and the maintainer ruled (2026-12-30) the dialog is
  not carried over from the story sample's controller.
- Reopens when: an actual user asks for dialog/narrative in a dungeon-like
  sample (then it is either a new portfolio sample or a dungeon phase —
  decided then), or the maintainer redirects.

### Per-state combat/calm themes in the dungeon
- What: two authored tracks (a calm theme, a combat theme) crossfaded by the mix-state driver on every state change, on top of the bus eases.
- Why not built: D35 keeps one looping gameplay track with the run-boundary crossfades (menu → gameplay → run-over); the #171 case is the mix answering the fight, not the playlist; two full tracks are a bigger maintainer content ask.
- Reopens when: the maintainer's listening session with the dungeon's audio content finds the single-track duck feels flat at the combat/calm edges.
