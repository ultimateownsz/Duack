# Phase 04: release prep

- Problem: the initiative's first three phases verified the skill
  contracts, shipped IntelliSense, and made the skills
  marketplace-ready, but the skills' `metadata.duack` stamps still name
  0.1.0-preview.5 (C2), the mechanical checks never validate skill
  frontmatter against the Agent Skills spec (the check that caught G20,
  the adapters skill's unquoted `core:` description, ran by hand), and
  the maintainer's post-tag steps live nowhere but the overview's
  recorded note.
- Shape: refresh the 15 skills' stamps to the shipping package version,
  wire `skills-ref validate` into `tools/plan_check.py` as a
  skipped-when-absent soft gate over every `duack-skills/*/SKILL.md`,
  and record the maintainer's release ritual — `release.ps1 -Version
  0.1.0-preview.6`, then the skills.sh pack built once from the freshly
  stamped tree, then the pack link beside the `npx skills add`
  one-liner in `duack-skills/README.md`.
- Caveats: C1, C2.
- Done: the stamps and the version notes name the shipping package
  version, every skill's frontmatter validates against the Agent Skills
  spec, `plan_check.py` validates it mechanically when the reference
  validator is installed and skips cleanly when it is absent, the
  changelog coupling rule is honored in both changelogs, and
  `python tools/plan_check.py` prints `pass`.

## Context

- Do not load: other phases' plan files, `docs/plans/vnext/`, or the
  landed initiatives — this doc plus `../overview.md` is the contract.
- Check: the `qa` verdict on the PR diff per the plan-phase PR gate
  (AGENTS.md), and `python tools/plan_check.py` printing `pass`.
- The version bump itself stays in `release.ps1` (its step 3), so the
  tagged commit is the versioned commit; no manual
  `Directory.Build.props` edit rides this phase's PR. C3: build, pack
  and trim evidence comes from CI, never assumed in this environment.

## Pinned metric

Before: undocumented public members in packed output — 0, enforced by
the phase-03 CI check. Target for this phase: unchanged — release prep
touches no library code, so the metric cannot move; the phase's own
number is the skill-frontmatter validation: 15 of 15 skills failed the
reference validator before this phase (G40, G41), 0 after. Record the
effect here when the phase lands.

Landed 2026-11-30 (#119): 15 of 15 skills validate clean; the metric's
0-undocumented stands untouched (no library change). On the way the new
gate failed honestly on every skill — see G40 and G41.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of one. Every tick lands in the same commit as the work it
describes.

- [x] Refresh the 15 skills' `metadata.duack` stamps and version notes
      to the shipping package version (#119)
- [x] Wire the Agent Skills reference validator into the mechanical
      checks as a skipped-when-absent soft gate over every
      `duack-skills/*/SKILL.md` (#119)
- [x] Fix what the new gate caught on its first run: the adapters
      skill's unquoted `core:` description (the G20-class failure the
      overview believed already fixed — G40) and the flow-sequence
      `packages:` lists every skill carried, which the validator's
      strict YAML parser rejects (G41) (#119)
- [x] Fold in the smaller XML-doc drift fix the core still carried: the
      invalid `SetMute` cref, the five ambiguous `Play`/`Advance`
      crefs, the cross-assembly `SoundEffectClipLibrary` reference, and
      the `paramref` on the `DefaultKey` const, so the build log carries
      zero XML-doc warnings (#114)
- [ ] Maintainer, once the preview.6 tag is live: run
      `release.ps1 -Version 0.1.0-preview.6` (bump, build, test, tag,
      push), build the skills.sh pack once from the freshly stamped
      tree, and record the pack link in `duack-skills/README.md` beside
      the `npx skills add` one-liner
- [x] Extend the release-time stamp refresh to the agent-plugin
      manifests: the `version` fields in `duack-skills/.claude-plugin/`,
      `duack-skills/.cursor-plugin/`, `duack-skills/.antigravity-plugin/`
      and the `.claude-plugin/` + `.cursor-plugin/` marketplace files
      join the `metadata.duack` stamps in the same release ritual, so
      they always name the shipping package version — one
      `tools/update_skill_versions.py` pass rewrites both, pinned
      test-first in `tools/tests/test_update_skill_versions.py`
      (stamped 0.1.0-preview.6 today; this covers every release after
      it) (#133)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order. The ID lands in both files in the same
commit as the work the decision describes.

- D40: the Agent Skills reference validator's installed command is
  `agentskills`, not `skills-ref` — the spec's docs name the tool
  `skills-ref` but the PyPI entry point installs `agentskills validate
  <skill-dir>`. The gate accepts either name on PATH so the check
  survives a future rename.
- G40: the adapters skill's unquoted `core:` description — the exact
  failure the overview cites as caught in phase-02 — was still in the
  tree; the overview's citation pointed at G20, which is
  02-working-contract's gotcha about lawsofux.com, a wrong
  cross-reference to an ID this initiative never assigned. The
  description is quoted now and the overview cites G40.
- G41: the validator's YAML parser is strictyaml, which rejects
  flow-style collections — every skill's `packages: [Duack, ...]`
  frontmatter line failed validation. Block-style lists are the only
  portable form; write frontmatter lists as `- ` items, never `[...]`.
- D42: the skills' `metadata.duack` stamps stay ahead at the shipping
  version and are never rewound to the released package to rehearse a
  release bump. The stamp claims "samples verified against", and the
  skills teach only the post-#107/#106/#36/#68 APIs, so a preview.5
  stamp would falsify that claim and contradict the Unreleased
  skills-changelog entry that records the refresh (#119). The bump
  itself is `tools/update_skill_versions.py` (#130) — manual
  post-verification bookkeeping, pinned by
  `tools/tests/test_update_skill_versions.py`, rehearsed with
  `--dry-run` (or on a scratch branch), and never wired into
  `release.ps1`/`release.yml`, which keep owning the package version.
- D41: the skills.sh pack's form copy, settled against the style
  contract (lead with what the user gets; seven named topic chunks;
  only claims the records back — the #92 audit's claim table and the
  mechanical frontmatter gate). Pack name: **Duack Game Audio**.
  Description: "Point your AI assistant at Duack and it writes working
  audio wiring: mixing, buses, ducking, crossfades, mix states,
  playlists, and SFX variation — 15 plain-Markdown skills whose
  snippets are verified against the shipped NuGet packages (MonoGame,
  KNI web, FlatRedBall 1 & 2), re-checked mechanically on each change
  by the docs-check workflow installing the validator." The pack link
  still lands in `duack-skills/README.md` beside the `npx skills add`
  one-liner per the maintainer box above.
