# Phase 03: authoring the role tag, and convert honoring it

- Problem: writing the role tag requires a binary file edit, and `convert`
  still refuses a tagged WAV in `SFX/` unless a playlist names it.
- Shape: a `duackcli tag` command (with an untag counterpart) writes the
  `LIST/INFO` value the core reads, preserving audio bytes; `convert`
  accepts the tag as a song-set source alongside the playlist. The
  tag command takes a role argument with the spec's values (#206);
  authoring may use Atl.NET after the round-trip spike (C8), and
  convert carries the tag into the OGG comment (C6).
- Caveats: C3 (core reads, CLI writes), C6 (convert carries the tag
  into OGG comments), C8 (tools-only tag library, MIT), C1 (duration
  warnings never classify).
- Done: a WAV tagged from the command line classifies as a track in the
  very next `scan`, and `convert` encodes it without a playlist entry.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the
  contract; pulling in more drags stale state into the work.
- Check: `dotnet test` green in the CLI tool tests (tag/untag
  round-trip, convert's tag-aware song set), `python
  tools/plan_check.py` printing `pass`; the test run is the evidence,
  recorded on #204 and #205.

## Pinned metric

Before: classification of fixture WAVs, unchanged by this phase.
Target for this phase: a tag authored through the CLI flips the
fixture's classification — the metric test of phase 02 goes red on an
untagged fixture and green after `duackcli tag`, exercised as a test.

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

- [x] tag/untag commands for both spec carriers (#206) - `LIST/INFO`
      for WAV, Vorbis comment for OGG, picked from the file extension -
      test-first, audio bytes preserved (#204)
- [x] convert treats a tagged WAV as a song without a playlist entry (#205)
- [x] `duackcli skill` command: prints the agent-facing skill text for the
      installed CLI version (and its version stamp), so an agent that finds
      the binary gets matching docs without the repo, README, or skills.sh -
      the runtime-discoverability bridge the catalog cannot provide, made
      drift-proof by the lockstep cli-v tags (#204)
- [x] docs: wiring duackcli into a consumer project - a copyable MSBuild
      pre-build target example that runs scan (and convert where wanted)
      before the game build, plus the CI-pipeline variant that gates on the
      scan report's strict-mode exit code, in the cli skill's established
      example-first shape (#207)
- [x] Atl.NET round-trip spike: role value survives save/load un-normalized (#204)
- [x] convert writes the role tag's Vorbis comment into OGG outputs (#205)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- `duackcli tag`/`untag` write the DUCK field on both carriers, picked
  from the extension; the audio `data` chunk survives a WAV round-trip
  byte-for-byte and an OGG stays playable after Atl.NET's comment
  re-serialization (#206) (#204).
- `duackcli skill` prints the cli SKILL.md embedded into the binary at
  build time, frontmatter and version stamp included; a test pins the
  printed `duack:` version to the running assembly's version (#204).
- Convert folds the tag into the same `isSong` bool the planner always
  took (a track tag converts without a playlist entry; an sfx tag does
  not), and a converted OGG carries its source's role tag in the
  Vorbis comment, loadable roles only, write failure warns and never
  fails the conversion (#205).
- The cli skill gains the build-wiring section in its example-first
  shape: an MSBuild pre-build target that regenerates the manifest on
  audio-tree change, a strict CI step that annotates from the report
  JSON, and the code-only call the same report answers (#207).
- The Atl.NET spike passed on OGG (role survives save/load un-normalized)
  and failed on WAV: the library drops INFO field ids it has no built-in
  mapping for, so `DUCK` vanished on save (#204).

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- **D30** — Atl.NET is the OGG authoring path but not the WAV one: it
  silently drops unknown `LIST/INFO` field ids (verified against 8.1.0:
  `AdditionalFields["DUCK"]` never reaches the file), so the WAV half
  of `RoleTagWriter` edits the RIFF by hand — parse chunks, rebuild the
  `INFO` list (or append one), fix the RIFF size, write atomically.
  Pure BCL, CLI-only per C3; the core reader is unchanged (#204).
