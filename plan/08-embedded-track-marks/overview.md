# 08-embedded-track-marks: a WAV can declare itself a music track wherever it sits

- Problem: the only way to say "this WAV is a music track" is putting it in
  `Tracks/`. A newcomer following the setup can drop a multi-minute song into
  `SFX/` and it silently becomes a sound effect — no signal at scan, convert,
  or runtime — and moving or renaming files is the only remedy.
- Tracking: none — the per-phase issues are #202, #203, #204, #205.
- Pinned metric: tagged WAVs sitting in `SFX/` that classify as track cues and
  probe their physical file, out of a fixture audio root: 0 today, all of the
  fixture after phase 2. Enforced by a headless classification test in
  `tests/Duack.Tests` (scan a fixture root, assert the cue lands in `Tracks`
  and `CandidatePaths` reaches the file under `SFX/`).

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: the duration heuristic is a warning, never a classification input.
  A long ambience loop in `SFX/` is legitimate; the heuristic must never
  move a cue between sets or alter the manifest.
- C2: the embedded RIFF `LIST/INFO` tag is the single authoritative mark.
  No filename infix, no sidecar list — one mark, embedded, strippable in
  any audio editor, invisible in playback and file listings.
- C3: the core reads marks; the CLI writes them. Tag authoring lives in
  `duackcli` (Tesler's Law, `design/ux-law-mapping.md`), never in
  `src/Duack`.
- C4: manifest schema changes bump `SchemaVersion` and keep every
  previously valid manifest loadable (`FromManifest` must not break
  existing two-array manifests).

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| (none yet) | |
