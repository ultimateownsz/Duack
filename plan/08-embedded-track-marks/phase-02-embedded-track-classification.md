# Phase 02: the embedded role tag, read end to end

- Problem: `AudioLibrary` classifies by directory only, so a tagged WAV
  in `SFX/` can never be a track cue — and even if it were, track cue
  probes never look in `SFX/`, so the loader would not find it.
- Shape: a pure-BCL RIFF `LIST/INFO` reader in the core, the `DUACK=` role tag
  with symmetric values, `ScanDirectory` honoring the tag and recording
  role plus physical path in the manifest, and `CandidatePaths` probing
  the physical path for tagged cues. The resolved role rides a
  precedence chain (tag, playlist, convention, default) with the
  deciding source recorded in the manifest (C5).
- Caveats: C2 (role tag), C5 (precedence chain, provenance),
  C7 (spec before reader), C4 (schema bump, old manifests keep
  loading).
- Done: the fixture-root test of the pinned metric is green — a tagged
  WAV in `SFX/` is a track cue whose candidates reach the file — and an
  untagged fixture scans exactly as before.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the
  contract; pulling in more drags stale state into the work.
- Check: `dotnet test` green in `tests/Duack.Tests` (fixture scan,
  manifest round-trip, candidate probing), `python tools/plan_check.py`
  printing `pass`; the test run is the evidence, recorded on #203.

## Pinned metric

Before: 0. Target for this phase: all tagged fixture WAVs classify as
tracks and probe their physical path. Record the actual effect here when
the phase lands, including regressions on the way.

Landed effect: both tagged fixture WAVs in SFX/ classify as track cues
and their candidates reach the physical files on the first probe; the
untagged and unknown-cue probe orders are pinned unchanged - the
metric's target is met with no regressions on the way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the slice or phase name; the
issue holds the problem, acceptance criteria and
repro; this file holds the status. End every implementing commit with a
`Refs: #N` footer so `git log --grep '#N'` gives the exact set to review,
document or revert. Review verdicts and listening results go in issue
comments as evidence, never as status.

- [x] the spec (#206) states the precedence chain up front - role tag first,
      playlist next, directory the fallback - as its first normative rule,
      so every consumer meets the tag-first/directory-fallback contract
      before any field detail (#206)
- [x] ClassificationSource enum mapping, test-first: every value round-trips
      through the source-generated context's wire strings, unknown wire values
      are rejected (strict at the trust boundary), and `Spatial` is absent
      from the enum until a user asks - the reserved-value rule made
      compiler-enforced (#203)
- [x] Vorbis comment role tag reader, test-first with fixture OGGs: a
      pure-BCL OGG page walk to the comment header (header parsing only,
      no decode) so a `DUACK=track` OGG in `SFX/` classifies by tag exactly
      like its WAV counterpart - without it, classification silently
      depends on the file's codec, the very divergence the initiative
      exists to remove (#203)
- [x] spec constants published as public consts in the core (the `DUACK`
      field name and the role values) so code-only authors and third-party
      tool implementers reference one definition instead of hand-typing
      magic strings from the spec (#206)
- [x] role tag value and scan classification, manifest schema version bump
      with old manifests still loadable (#203)
- [x] CandidatePaths probes the recorded physical path for tagged cues (#203)
- [x] pinned-metric fixture test in tests/Duack.Tests (#203)
- [x] docs: role-based classification and its effect on auto-playlists in
      the audio-library skill's established example-first shape - including
      the desktop note that desktop scans live and ships no manifest; the
      manifest is the web head's stand-in for the directory walk, not the
      feature itself (#203)
- [x] MIGRATION.md entry for the manifest schema bump, in the file's
      established shapes: a "New in <preview> (not a break)" section for the
      role tag and classification surfaces (duackcli tag, scan entries), and
      a "behavior/format changes" bullet stating that manifests gain per-cue
      `entries` (role, classified_by, path), that version 1 manifests keep
      loading unchanged, and that re-running `duackcli scan` picks up roles
      while doing nothing stays valid - plus the intro line updated from
      "the 0.1.0-preview.6 line" to the shipping preview (#203)
- [x] reserved-value tolerance fixture, test-first: a WAV carrying the
      reserved `DUACK=spatial` value scans without failing, classifies by
      directory exactly as an untagged file, and warns - the C7
      unknown-value rule proven on disk, the extension path the spec (#206)
      promises its future readers (#203)
- [x] published role tag spec: carrier mapping, role values, normative rules (#206)
- [x] symmetric role resolution: DUACK=sfx honored, a tagged SFX may sit
      in Tracks/, provenance in the manifest (#203)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- AudioRole/ClassificationSource round-trip their snake_case wire strings; unknown
  values throw at the trust boundary; the enum carries no spatial member (#203)
- Spec constants published: AudioRoleTag.FieldName (DUACK), ValueOf/Parse for the
- Vorbis comment reader walks the OGG pages to the comment header (vorbis 0x03 packet and OpusTags share the structure) and finds the DUCK field among its KEY=value strings, both codecs, test-first (#203)
- Scan honors the DUCK role tag both directions; the manifest (schema 2) records role, classified_by, and physical path per cue; version 1 manifests load unchanged (#203)
- CandidatePaths probes a tag-classified cue's physical path first, convention probes as fallback, untagged order pinned unchanged; the manifest-rebuilt library (web head shape) probes the same path (#203)
- The pinned metric is enforced headless: tagged WAVs in SFX/ classify as track cues and their candidates reach the physical files (#203)
- The spec (the audio-library skill's references/role-tag-spec.md) states the precedence chain as its first normative rule, then carriers, values, and tool rules; the reserved-value tolerance is proven on disk by the classification fixtures (#206)
- Symmetric resolution pinned: an sfx-tagged WAV in Tracks/ classifies as sfx with no warning, its entry and probing recorded (#203)
- audio-library skill: the DUCK role tag section (precedence, carriers, Entries, probing, auto-playlists, desktop note) and the schema 2 manifest note (#203)
- MIGRATION.md: the schema bump as a behavior/format change (v1 keeps loading) and the role tag as new (#203)
  role values, SpatialValue reserved - one definition for core, CLI, and third-party
  tools (#206)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D20: the wire strings ride derived JsonStringEnumConverter classes
  (AudioRoleJsonConverter, ClassificationSourceJsonConverter) with the
  snake-case policy and allowIntegerValues:false baked into the base
  call - net10.0's JsonSourceGenerationOptions has UseStringEnumConverter
  but no EnumNamingPolicy, and attribute-usable constructors cannot take
  the policy as an argument.
- D21: the enum surface is exposed through a public wrapper
  (AudioRoleTagJson over the internal context), mirroring the
  AudioLibraryManifestJson precedent, so tests and consumers never touch
  the source-generated context directly.

- D22: the role tag's field id is `DUCK` (4 bytes), not `DUACK`: RIFF
  LIST/INFO sub-chunk ids are four-character codes by format constraint,
  and DUCK is equally valid as an OGG Vorbis comment field name - one
  spelling across both carriers. The library name stays 5 letters; the
  field id is its 4CC.
- D23: the scan's warning surface is an optional ICollection<string> collector on a ScanDirectory overload (the signature stays backward-compatible); the manifest stores entries as a cue-keyed map with role/classified_by/path, and FromManifest drops entries naming no discovered cue - hand edits survive only when they stay consistent with the sets.
- G20: the first reader draft compared against a 5-byte `DUACK` id and
  silently matched nothing - the red run caught it test-first (a
  well-formed tagged WAV read no tag), and the fixture helper now
  defaults to AudioRoleTag.FieldName so the tests can never drift from
  the spec constant again.
