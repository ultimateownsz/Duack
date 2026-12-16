# Phase 01: skill-contract-audit

- Problem: the 15 `duack-skills/` skills are the library's storefront —
  a consumer's AI assistant reads them instead of the changelog — and
  several behavior claims predate unreleased changes (pause freezing
  the whole state machine, `TransitionFromTrack` null on a fresh
  fade-in, the seek-verify retry loop). No pass re-checks signatures
  and claims against the code at HEAD, and a skill showing a wrong
  contract is worse than no skill: it is misleading marketing.
- Shape: a read-only agent audit over every `SKILL.md` in three lenses
  — API contract accuracy against `src/` at HEAD (the api-reviewer
  lens), behavior claims against the tests that pin them (the `qa`
  lens), and the docs-writer style contract (`.opencode/style-guide.md`).
  Findings are fixed as doc edits; no library behavior changes.
- Caveats: C1, C2.
- Done: every API name, signature, parameter order, and return
  contract shown in a skill matches `src/` at HEAD; every behavior
  claim is backed by a test or by code at HEAD, with the claim table
  recorded in this doc; the style contract passes over all 15 skills;
  every finding carries its `duack-skills/CHANGELOG.md` line and main
  changelog entry; `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files, `docs/plans/vnext/`, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: the `qa` verdict on the PR diff per the plan-phase PR gate
  (AGENTS.md), recorded in `docs/plans/vnext/REVIEWS.md`.

## Pinned metric

Before: unverified API claims across the 15 skills — count unknown; no
pass has ever re-checked them (the audit establishes the baseline).
Target for this phase: 0 unverified claims, with the claim table
recorded here. Record the actual count and the findings fixed when the
phase lands.

Landed 2026-11-30 (#92): 15 skills audited, 1 finding (the playlists
skill's removed-API example, fixed in this phase), 0 unverified claims
remaining; the claim table above is the evidence record. The style
contract passed via the existing mechanical jargon gate plus the
docs-writer lens during the audit; `plan_check.py` prints `pass`.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the slice or phase name; the
issue holds the problem, acceptance criteria and repro; this file holds
the status. End every implementing commit with a `Refs: #N` footer so
`git log --grep '#N'` gives the exact set to review, document or revert.
Review verdicts and audit evidence go in issue comments as evidence,
never as status.

- [x] Walk every `SKILL.md`'s API names, signatures, parameter orders,
      and return contracts against `src/` at HEAD; record the claim
      table (skill, claim, evidence or finding) here (#92)
- [x] Verify each skill's behavior claims against the tests that pin
      them; flag claims pinned by nothing (#92)
- [x] Run the docs-writer style contract (`.opencode/style-guide.md` four
      laws, tone, no plan jargon) over all 15 skills (#92)
- [x] Fix every finding as a doc edit, each with its
      `duack-skills/CHANGELOG.md` line and main changelog entry (#92)
- [x] Record the final claim table and counts in this doc; tick and
      move the index row in the same commit (#92)

## Claim table (audited 2026-11-30 at HEAD `a1c42dd`)

| Skill | Claims checked | Evidence / finding |
|---|---|---|
| adapters | backend/clip class names and seams | all exist in `src/Duack`, `src/Duack.MonoGame`, `src/Duack.KNI` |
| audio-core | `With*` builder surface, install block, backend split | `AudioConfigBuilder.cs`; overlap claims live in crossfade, verified there |
| audio-library | `ScanDirectory`, `CandidatePaths`, `SfxDirectoryName` ("SFX"), manifest context | `AudioLibrary.cs`; rename test-pinned (#2) |
| buses | `SetBus`/`SetMute`, `BusView` fields incl. `DuckRatio`/`StateFactor`, `StateFactorOf`, `DuckRatioFor` | `BusMixer.cs` |
| cli | `duackcli convert/scan/normalize`, `dotnet tool install --global DuackCli` | `tools/DuackCli` README |
| concurrency | `WithVoiceLimit`/`WithCueVoiceLimit`, `VoiceStealingPolicy.Oldest`, `SfxPlayResult` members | `VoiceLimitConfig.cs:69-80`, `AudioConfigBuilder.cs` |
| config | flat bus table; no `MasterVolume` properties | `AudioConfig.cs` (#36) |
| crossfade | `Pause`/`Resume`/`IsPaused`, `TransitionFromTrack` null on fresh fade-in, `Stop(fadeOutSeconds)` precedence, overlap vs sequenced | `MusicManager.cs:87-114,343,377`; `SoundEffectMusicBackend.cs:34`; `MediaPlayerMusicBackend.cs:56` |
| ducking | `SetDuck`, `ReleaseDucks`, `IsDuckReady`, `WithDuckSource`, `DuckRatioFor` | `MusicManager.cs:312-318`, `DuckMixer.cs` |
| mix-states | `WithMixState`/`ApplyState`/`TransitionTo`, factor layer multiplies, per-mixer ease, loud unknown states | `MixState*`; test-pinned (#46, #68) |
| playlists | `Track(name, context, fadeIn, fadeOut)`, enum members, `ToPlaylist(context, repeat, shuffle)`, `PlaylistFellBack` | `PlaylistConfigBuilder.cs:38`, `PlaylistConfig.cs:6-30`, `AudioLibrary.cs:160`, `MusicManager.cs:186` — **FINDING: the config-embedding section showed `WithPlaylists`, removed with #10 (fixed) |
| player-settings | stores, `ApplyOverrides`/`SaveOverrides`/`ClearOverrides`, diagnostics console by default | `PlayerSettings.cs:27` (default restored by `d9c4c3d`; the skill matches HEAD, the superseded 2026-10-29 entry documents the shipped preview.5 state) |
| sfx-variation | `CueVariation`, `MarbleBag<T>`, `SfxManager.Play` | `CueVariation.cs` |
| spatial | `SetListener`/`PlayAt`/`SfxSpatialVoice`, both backends implement `ISfxPositionalBackend`, panner-vs-`Pan` difference | `SfxSpatialVoice.cs`, `WebAudioSfxBackend.cs:31`, `SoundEffectSfxBackend.cs` |
| track-duration | `SupportsSeek`/`Seek` false-means-dropped, web duration zero, `ISeekableAudioClip` | `MediaPlayerMusicBackend.cs:75`, `SoundEffectMusicBackend.cs:55`; Known Limitations entry |

Counts: 15 skills audited, 1 finding (fixed in this phase), 0
unverified claims remaining.

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- G10: skill samples are markdown, never compiled - a wrong contract
  survives until a pass checks signatures by hand (the one finding sat
  in the storefront through the #10 removal). The claim table above is
  the re-derivable evidence record.
- D10: the `WithPlaylists` config embedding is not restored - #10
  removed JSON config embedding deliberately (this preview is
  code-first); the playlists skill now teaches the standalone
  `PlaylistJson` round-trip and the `MusicPlaylistController` wiring
  instead.
