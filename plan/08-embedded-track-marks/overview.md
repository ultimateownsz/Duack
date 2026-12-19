# 08-embedded-track-marks: a WAV can declare itself a music track wherever it sits

- Problem: the only way to say "this WAV is a music track" is putting it in
  `Tracks/`. A newcomer following the setup can drop a multi-minute song into
  `SFX/` and it silently becomes a sound effect — no signal at scan, convert,
  or runtime — and moving or renaming files is the only remedy.
- Tracking: landed 2026-12-18 — every phase is done (index rows Landed) and
  every issue is closed: #202 via PR #209, #203/#206 via PR #211, #204 via
  PR #212, #205 via PR #217, #207 via PR #219.
- Pinned metric: tagged WAVs sitting in `SFX/` that classify as track cues and
  probe their physical file, out of a fixture audio root. Actual effect at
  landing: the metric holds green — the classification tests
  (`AudioLibraryScanClassificationTests`, `CandidatePathsRoleTagTests`) scan a
  fixture root and assert the tagged cue lands in `Tracks` and
  `CandidatePaths` reaches the file under `SFX/`; the report phase added the
  ambiguity-count metric (1 with the misfiled fixture, 0 with it removed,
  strict exit follows the count) pinned by `ScanReportTests`.

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39
- phase-04: D40 to D49, G40 to G49

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C1: the duration heuristic is a warning, never a classification input.
  A long ambience loop in `SFX/` is legitimate; the heuristic must never
  move a cue between sets or alter the manifest.
- C2: the embedded RIFF `LIST/INFO` role tag is the single authoritative declaration,
  a role field with symmetric values (`DUACK=track`, `DUACK=sfx`): a
  tagged track classifies as a track anywhere, a tagged SFX may sit in
  `Tracks/`. `DUACK=spatial` is a reserved value, not honored until a
  user asks for it. No filename infix, no sidecar list — one role tag,
  embedded, strippable in any audio editor, invisible in playback and
  file listings.
- C3: the core reads role tags; the CLI writes them. Tag authoring lives in
  `duackcli` (Tesler's Law, `design/ux-law-mapping.md`), never in
  `src/Duack`.
- C4: manifest schema changes bump `SchemaVersion` and keep every
  previously valid manifest loadable (`FromManifest` must not break
  existing two-array manifests).
- C5: role resolution is a precedence chain — role tag, then playlist
  membership, then directory convention, then default. First match
  decides; conflicts warn but never fail. The manifest records the
  resolved role and the deciding source (provenance); provenance is
  what makes clashes visible and testable.
- C6: a tool that changes one representation keeps the others in sync
  (the Opus consistency rule, RFC 7845): `convert` writes the role tag's
  equivalent Vorbis comment into OGG outputs, and `scan` and `tag`
  keep tag and manifest together.
- C7: the role tag is a published, codec-independent spec (#206) before the
  reader lands: carrier mapping per codec (LIST/INFO for WAV, Vorbis
  comment for OGG/FLAC; reserved: TXXX for MP3, ilst for M4A) and the
  rules of C5 and C6 stated normatively (the tag wins when present; a
  missing or unknown tag must not fail; tools keep representations
  consistent), so any consumer can author or strip the tag with
  existing tag tools.
- C8: tag libraries live in the tools only, and only if MIT. Atl.NET
  (`z440.atl.core`) is the candidate for authoring and cross-codec
  duration, adopted only after the round-trip spike (the role value
  survives its LIST/AdditionalFields writing un-normalized). TagLib#
  is out (LGPL-2.1). The game core keeps hand-rolled pure-BCL readers
  and never references a tag library, so web builds are unaffected.
- C9: scan findings are a report, not print statements (#207): role
  resolution and warnings live in a component usable without the CLI,
  exposing a ScanReport (resolved role, deciding source, warnings,
  ambiguity count); the CLI adds strict-mode exit codes and
  machine-readable output for CI.

- C10: the field is named `role` on purpose. The conventional audio terms
  are taken or colliding here: `type` reads as file type next to the
  extension talk in the same manifest and warnings, and `category` blurs
  with bus/mix-state grouping. `role` names authored intent, which is the
  distinction the tag exists to make (measured facts like channel count
  are derived, never authored). Renaming is cheap only until the spec
  (#206) is published; a real consumer misreading it is the incident that
  reopens the naming per `design/ux-law-mapping.md`'s add-on trigger. The
  manifest's provenance field is `classified_by` (snake_case, like
  `schema_version`), not `source` and not `decided_by`: OBS vocabulary
  reserves `source` for audio inputs (Mic/Aux, Desktop Audio), the
  field answers how a cue got classified rather than what feeds the
  signal chain, and `classified_by` names the verb the scanner performs
  (AudioLibrary's own contract says it classifies), pairing with `role`
  as verb + result. Verbose sentence-shaped names such as
  `source_is_classified_by` fail chunking and reimport the colliding
  word. Same timing rule applies - free until the spec (#206)
  publishes. The embedded declaration is named `tag` (the two-word
  spec term is "the `DUACK` role tag"), not `mark`: tagging is the
  audio vocabulary (ID3, Vorbis comments, tag editors) and the CLI
  verb is already `duackcli tag` - two names for one concept is
  cognitive load with no payoff. The `classified_by` wire value is
  `"tag"` accordingly.
## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| `DUACK=spatial` is a reserved value, not a role | No consumer has asked for spatial classification; honoring it would invent a third cue set nobody uses yet. The spec names it reserved so a reader knows it is deliberate. |
| Unloadable-file findings stay CLI print-only | Wrong type or cased-extension files are skipped by the scan and never classify; they are a consumer-content typo, not a role finding, so the report carries classification and duration findings only in v1. |
| Role-treatment composition is open | Experiment 11 asks whether a role cue played through the wrong manager's path applies the correct treatment or refuses loudly; it is a measured experiment, not a gap this initiative owed. |

