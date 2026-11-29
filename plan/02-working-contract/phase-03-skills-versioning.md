Phase 03: skills-versioning

- Problem: `duack-skills/` is copied into consumers' projects
  (`.claude/skills/` and equivalents), so once copied a skill never
  receives updates — when a breaking API change lands, the consumer's
  skill silently rots and their AI assistant writes code that no longer
  compiles against the installed package.
- Shape: every `SKILL.md` frontmatter gains a `duack:` field holding
  the package version its samples were last verified against;
  `duack-skills/CHANGELOG.md` records one dated line per skill per
  change, pointing at the main CHANGELOG entry and PR rather than
  restating it; a migration summary surface collects the breaking
  changes since the last shipped preview in one place with old → new
  line pairs, seeded from the Unreleased section forward.
- Caveats: C1, C3, C4.
- Done: all 15 `SKILL.md` files carry the `duack:` field
  (pinned metric (2): 15 of 15), verified harmless in the named
  consumer tools; the skills changelog exists with entries seeded from
  the recent preview-breaking changes; the migration surface exists
  and links from the README and `duack-skills/README.md`, whose copy
  instructions state the changelog ships with the skills; the
  `docs-writer` brief's surface list names the skills changelog;
  `plan_check.py` passes.

## Pinned metric

Before: 0 of 15 skills carry a version field; consumers have no way to
detect a stale copy. Target for this phase: 15 of 15 `SKILL.md` files
carry `duack:`, each valued at the preview version its samples verify
against at execution time (likely the first preview after
`0.1.0-preview.4`; the value is decided and recorded here, never
carried over from plan time); the check is a frontmatter grep recorded
in this doc. Record the actual count, the value, and the grep here when
the phase lands.

Landed 2026-11-30 (#83): 15 of 15. Grep: `grep -c 'duack:'
duack-skills/*/SKILL.md` summed over the 15 files = 15. Value:
`0.1.0-preview.5` (the `Version` in `Directory.Build.props`, the first
preview after 0.1.0-preview.4). The field rides under the spec-defined
`metadata` map as `metadata.duack` (D30), so the harmless-ignore
verification is spec conformance by construction: `metadata` is a
defined field of the Agent Skills specification, not an unknown one.

## Work

The checkbox list is the phase's truth. Each box carries its issue
number, created before the work starts: `- [ ] <step> (#N)`.

- [x] Add the `duack:` frontmatter version field to all 15
  `SKILL.md` files, valued at the preview version the samples verify
  against when this phase lands (decided and recorded in this doc at
  execution time), with one line in each skill's intro telling the
  consumer what the field means (a stale copy against a newer package
  should be re-copied after checking the migration notes). Before
  shipping the field, verify it is ignored harmlessly by the named
  consumer tools (Claude Code, OpenCode) — an unknown frontmatter key
  must not warn or reject. (#83)
- [x] Update `duack-skills/README.md` copy instructions: the
  directory copy (`cp -r duack-skills/. ...`) now ships the skills
  changelog into the consumer's skill folder — decide and state that
  as intended (a stale-copy consumer lands on the changelog), and add
  one line telling the consumer what the changelog file is for. (#83)
- [x] Create `duack-skills/CHANGELOG.md`: one line per skill per
  change, dated, referencing the main CHANGELOG entry and PR number
  (`skill — what changed (#PR)`); seed it from the recent
  preview-breaking changes (the bus-table unification, the "sfx" duck
  fold, the mix-state factor layer). (#83)
- [x] Add the migration summary surface (a pinned README section or a
  short `MIGRATION.md`): every breaking change since the last shipped
  preview as old → new pairs (`AudioConfig.MasterVolume` →
  `builder.WithBusVolume("master", ...)` style), one line per break,
  linked from `duack-skills/README.md` so a consumer with a stale skill
  lands somewhere useful. (#83)
- [x] Update the `docs-writer` brief's surface list by name —
  surface 2 becomes the skills and their changelog
  (`duack-skills/<topic>/SKILL.md` plus
  `duack-skills/CHANGELOG.md`) — and the future `api-reviewer`
  expectation: a diff touching public API surface must touch the
  matching skill and skills-changelog line, or state why not in the
  changelog entry. Lands in the same PR as the field and the changelog,
  not from memory later. (#83)
- [x] Record the pinned-metric count in this doc and tick the boxes
  in the same commit as the work. (#83)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order.

- D30: the version field rides under the `metadata` map of the Agent
  Skills specification (https://agentskills.io/specification) as
  `metadata.duack: 0.1.0-preview.5`, not as a top-level `duack:` key.
  The specification defines `metadata` as the arbitrary string-to-string
  map for exactly this purpose and recommends unique key names, so the
  named consumer tools accept the field by construction; the
  harmless-ignore verification is spec conformance. Pointed at by the
  maintainer at execution time. (#83)
- G30: the verified-against value is the package `Version` in
  `Directory.Build.props` (`0.1.0-preview.5`), the first preview after
  the last shipped 0.1.0-preview.4; the skills' samples compile against
  this version on master at the time of landing.
