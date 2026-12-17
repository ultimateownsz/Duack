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
- What: a typed classification model for source files so the CLI and the
  library can tell a music track from a sound effect from a spatial (2D/3D)
  source without relying on directory placement - Stride-style asset
  properties. Candidate mechanisms, possibly combined: filename conventions
  (`name.MusicTrack.ogg`, `name.SFX.wav`, `.Spatial2D`/`.Spatial3D`), metadata
  embedded in the source file itself, and an extensible `<T>`-shaped property
  surface so consumers can attach their own keys (e.g. custom codecs like
  `.mp3`) without core support; possibly a generated preset or manifest so a
  user following the documented setup gets correct classification for free.
  A future `.Duack` container format could hold the same data, but the
  container itself is deliberately out of scope here.
- Why not built: nothing in Duack's surface today reads asset properties -
  classification is directory- and call-site-driven (music backends vs SFX
  backends vs the AudioLibrary), no user has reported a misclassified file
  after following the setup, and filename-suffix conventions sit next to the
  codec-resolution candidate-order question already registered separately
  (per-head extension conventions are that entry's reopen condition, not
  this one's). Stride compatibility is explicitly not a priority.
- Reopens when: a real user following the documented setup reports a source
  file that landed on the wrong surface with no signal (a music track treated
  as an SFX or vice versa, silently misbehaving), or a real consumer asks to
  author asset properties that the CLI, a config builder, or a preset
  generator should read and validate at startup.
