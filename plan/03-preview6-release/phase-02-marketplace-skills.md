# Phase 02: marketplace-skills

- Problem: the skills are the storefront, but a consumer picking one
  skill cannot tell which NuGet package(s) that feature needs or where
  it works (desktop vs browser/WASM). Only `audio-core` carries
  install lines, no skill states its availability, and the frontmatter
  names a Duack version but not the packages involved.
- Shape: doc edits over the 15 `SKILL.md` files — a short per-skill
  Install section naming exactly the packages the feature needs, one
  availability line (desktop / browser-WASM / both) verified against
  `src/` at HEAD, and a `metadata.packages` frontmatter list so
  tooling can match a skill to installed packages. No library
  behavior changes.
- Caveats: C1, C2 (the `metadata.duack` stamps stay at
  0.1.0-preview.5 until the release-prep phase).
- Done: every skill carries its install section, availability line,
  and package list, each accurate against `src/` at HEAD; every change
  rides both `duack-skills/CHANGELOG.md` and the main changelog;
  `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files, `docs/plans/vnext/`, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: the `qa` verdict on the PR diff per the plan-phase PR gate
  (AGENTS.md), recorded in `docs/plans/vnext/REVIEWS.md`, and
  `python tools/plan_check.py` printing `pass`.

## Pinned metric

Before: 14 of 15 skills carry no install lines (only `audio-core`
does), 0 skills state availability, 0 skills list their packages in
frontmatter. Target for this phase: 15 of 15 on all three counts, with
the per-skill package/availability table recorded here as the evidence
when the phase lands.

Landed 2026-11-30 (#100): 15 of 15 on all three counts — the table
below is the evidence record. `plan_check.py` prints `pass`.

| Skill | Packages | Availability |
|---|---|---|
| adapters | Duack, Duack.MonoGame, Duack.KNI | both — core is engine-free; adapters put it on a platform |
| audio-core | Duack, Duack.MonoGame, Duack.KNI | both (install block already existed; availability line added) |
| audio-library | Duack, Duack.MonoGame, Duack.KNI | both — web head reads an `AudioLibraryManifest` |
| buses | Duack, Duack.MonoGame, Duack.KNI | both |
| cli | DuackCli (`dotnet tool install --global DuackCli`) | desktop-only tooling |
| concurrency | Duack, Duack.MonoGame, Duack.KNI | both |
| config | Duack | both — authoring is pure core; adapter for playback |
| crossfade | Duack, Duack.MonoGame, Duack.KNI | both — desktop overlaps, web sequences |
| ducking | Duack, Duack.MonoGame, Duack.KNI | both |
| mix-states | Duack, Duack.MonoGame, Duack.KNI | both |
| player-settings | Duack, Duack.MonoGame, Duack.KNI | both — web store ships in `Duack.KNI` (`localStorage`) |
| playlists | Duack, Duack.MonoGame, Duack.KNI | both |
| sfx-variation | Duack, Duack.MonoGame, Duack.KNI | both |
| spatial | Duack, Duack.MonoGame, Duack.KNI | both — both backends implement `ISfxPositionalBackend` |
| track-duration | Duack, Duack.MonoGame, Duack.KNI | both — web reports no duration; desktop seek needs `ISeekableAudioClip` |

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits,
never the slice or phase name; the issue holds the problem, acceptance
criteria and repro; this file holds the status. End every implementing
commit with a `Refs: #N` footer so `git log --grep '#N'` gives the
exact set to review, document or revert. Review verdicts and audit
evidence go in issue comments as evidence, never as status.

- [x] Add a per-skill Install section naming exactly the packages the
      feature needs (`Duack` core plus the adapter(s), or the
      `DuackCli` dotnet tool), with `--prerelease` where applicable (#100)
- [x] Add a per-skill availability line (desktop / browser-WASM /
      both), verified against `src/` at HEAD, near the top of each
      skill (#100)
- [x] Add the `metadata.packages` frontmatter list to every skill;
      `metadata.duack` stays at 0.1.0-preview.5 (#100)
- [x] Record the per-skill package/availability table here and tick
      the boxes, with `duack-skills/CHANGELOG.md` lines and the main
      changelog entry landing in the same commit (#100)
- [x] Ship the skills.sh discovery contract: a root `skills.sh.json`
      declaring `./duack-skills` as the skill container, so
      `npx skills add ultimateownsz/Duack` finds all 15 skills
      deterministically instead of via the CLI's recursive fallback (#100)
- [x] Declare `license: MIT` in every skill's frontmatter, so a copied
      skill carries its license without the repository's root `LICENSE`
      file (#100)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D20: the `metadata.packages` frontmatter list names the packages a
  skill's feature involves, not a mandatory install set — the install
  section says to pick one adapter (both only for a both-heads game);
  the `cli` skill lists `DuackCli` (a dotnet tool, not a package
  reference), `config` lists only `Duack` because authoring is pure
  core.
- D21: the skills ship on skills.sh via the official
  `skills.sh.json` custom-paths contract (`./duack-skills`), not the
  CLI's recursive fallback - `duack-skills/` is not one of the
  standard discovery locations (`skills/`, `.claude/skills/`, and so
  on), so without the file `npx skills add ultimateownsz/Duack`
  relied on an undocumented behavior. The skills' frontmatter needs
  nothing else: `name` (already lowercase-hyphen) and `description`
  are the only required fields, and `metadata.duack`/`metadata.packages`
  ride as inert YAML keys (skills.sh only gives `metadata.internal`
  meaning).
