# AGENTS.md

Duack is a small, backend-agnostic audio library (mixing, ducking, crossfade, player
settings) extracted from a production game and published as preview NuGet packages.

## Changelog discipline

Every code change is recorded in `CHANGELOG.md` under `## [Unreleased]`, in the appropriate
`### Added` / `### Changed` / `### Deprecated` / `### Removed` / `### Fixed` /
`### Known Limitations` category, before it lands. The format follows Keep a Changelog:
categories sit directly under the version heading and the date lives only on that heading -
the release workflow assigns it from the tag (`release.yml` promotes `## [Unreleased]` on
publish); entries carry no date subheadings. A category heading appears once per version
section: append the entry to the existing `###` heading, never a second block
(`tools/plan_check.py` fails the docs check on a duplicate in `[Unreleased]`). Released
sections written before this
convention keep their historical shape.

Every entry is the headline, not the article (#222): one to three lines, effect-first,
with a scope qualifier when the change is not for everyone and an action only when it is
not "nothing". The docs-writer still asks all three upgrade questions - what changed, who
notices, what to do - but only the first prints inline by default; the full treatment
lives in the phase doc's shipped-notes ledger and the audit log. Keep implementation
detail and the PR/issue reference (`(#123)`, which surfaces in the auto-generated release
notes) secondary. Describe fixes by their effect, keep enough technical context to recognize the
fix, spell out internal shorthand on first use, and link `duack-skills/MIGRATION.md` from
breaking or configuration changes. Contributor and process changes (CI, review tooling,
plan-workspace work) go under `### Internal` so the user-facing categories stay clean. For
fixes, still record the symptom plus enough reproduction detail to re-verify or revert. Do
not edit code without reflecting it there. The entry contract's full form is
`.opencode/style-guide.md`'s "Changelog entries" section; the `docs-writer` brief reviews
entries against it.

Identify changes by PR/issue number only — never by plan-slice or
phase names ("slice F's readback", "phase 02 work", and so on). The issue
reference already says everything a reader needs; the release date is the
version heading's. Slice names rot: every entry that names a slice is a
manual fix-up none of the tooling can keep consistent. Slice/phase tracking
belongs where it is maintained automatically: the plan workspace
(`plan/`).

Plan-phase entries are compiled, not recalled. A phase doc's
`## Shipped notes` section is the ledger: one line per ticked box,
written in the same commit as the tick, in changelog voice and citing
the box's issue number — or `internal (#N)` when the user notices
nothing. At QA the `docs-writer` compiles the user-facing lines into
`[Unreleased]` (the full entry contract is `.opencode/style-guide.md`)
and skips `internal` lines; the `changelog-auditor` then reads the
ledger against the compiled section, read-only, findings only. An
entry's issue number is copied from its ledger line, never
reconstructed from memory: a duplicated or missing issue reference is
a provenance failure. The audit log stays date-keyed on purpose: it is
an evidence journal whose verdicts cite real dates and heads, not a
consumer diff surface a package version could address.
Plan and design docs never carry changelog
sections (`tools/plan_check.py` fails one) — the ledger records
outcomes, the changelog the compiled release view — and a one-off
change outside the plan writes its entry directly, still before it
lands.

Documentation itself (plain-English tone, minimal why-only comments, the
XML doc contract for public API) is the `docs-writer` agent's brief; consult
`.opencode/agents/docs-writer.md` before writing or reviewing prose docs.

Version numbers follow CONTRIBUTING.md's "Versioning" section: 0.x while in
preview, every release bumps the base version (patch for fixes and additions,
minor for a breaking API change) and starts at `preview.1`, the counter is
reserved for re-publishing the same version, and 1.0.0 is a later decision,
not a planned milestone.

## Test-Driven Development (non-negotiable)

Any refactor of existing behavior and any creation of new behavior is written test-first:

1. **Red** — write a failing test that pins the expected behavior. Run it and confirm it
   fails for the reason you expect.
2. **Green** — implement the minimum production change to make it pass.
3. **Refactor** — clean up, then re-run the whole suite (both `CodeOnly` and
   `JsonRoundTrip`), not just the new test.

A change that ships with no test needs a written reason in the changelog entry.

## Hard architectural rules

- `src/Duack` is **pure BCL** (`System.Text.Json` only). It must build and test with no
  engine/XNA/MonoGame/KNI package present. Never add a package or project reference to it.
- Backend glue (engine, XNA, browser interop) lives in adapter packages, not the core.
- **This preview is code-first.** The configuration surface is the C# API
  (`AudioConfigBuilder`, `PlaylistConfigBuilder`, model objects). JSON remains only for active
  persistence and tooling formats: standalone playlists, audio manifests, player settings.
- The API term is **context** (OBS-style "scene" framing in prose docs only);
  do not rename it to "Scene" in code.
- **Preview API discipline: additive changes first.** A breaking change needs a
  written additive-first justification (why no additive shape worked), a CHANGELOG
  "preview breaking" entry carrying a "What breaks for consumers" paragraph, and
  matching `duack-skills/` updates. Each breaking surface gets its own changelog
  entry so it stays an independent revert unit. `[Obsolete]` never ships during
  preview: an unused surface is removed (a preview break with its own entry) or kept
  with a stated reason. A deprecation attribute is one more thing a consumer reads
  past on an API that is still moving.
- **Code comments state rules, not plan-file shorthands.** A `C7` or `D40` means
  nothing to a reader without the planning workspace open - plan IDs (`C<n>`, `D<n>`,
  `G<n>`) live in the plan docs, which cite issues. Code comments state the rule itself
  or cite the issue number (`#207`); `tools/plan_check.py` fails a plan ID in a `.cs`
  comment. Consumer-facing prose (README, skills, changelog) is checked separately and
  has its own jargon rule.
- **No stackalloc inside a loop** (CA2014, a build error via `.editorconfig`, not a
  review-time warning): a loop that stackallocs its scratch buffer every iteration
  can overflow the stack on long inputs. Declare the buffer once beside the loop and
  write into it each iteration. Found twice in one day (the duration readers, then
  the LIST writer), so the build now refuses the pattern outright.
- Playlists have their OWN source-generated context (`Duack.PlaylistJson`), so the AOT web
  head can read standalone playlist files at runtime; a game may author them in code with
  `PlaylistConfigBuilder`. The CLI's `PlaylistFile` delegates to `PlaylistJson`, so tool and
  runtime never drift on the format.

## Layout

- `src/Duack` — the library (pure BCL).
- `src/Duack.MonoGame` — desktop adapter: `IMusicBackend` over MonoGame `SoundEffectInstance`,
  plus `SoundEffectSfxBackend` (the core `ISfxBackend`) over the clip seams.
- `src/Duack.KNI` — web adapter: `IMusicBackend` over the platform `MediaPlayer`, plus the browser
  `localStorage` settings storage.
- `tests/Duack.Tests/CodeOnly` — behavior with no serialization surface.
- `tests/Duack.Tests/JsonRoundTrip` — active player-settings and manifest wire-format pins.
- `tests/Duack.Adapters.Tests` — behavior of the two adapter packages, driven through their
  headless seams (fake clip library / fake media-player host); no audio device or browser needed.
- `tools/DuackCli` — the desktop-only `duackcli` CLI (`convert`/`scan`/`normalize`); the only
  place `NAudio`/`OggVorbisEncoder` live. Never referenced by `src/` or `samples/`. See its
  `README.md` for the CLI and standalone playlist format.
- `tests/Duack.Tools.Tests` — the tool's pure logic plus CLI end-to-end (exit codes +
  filesystem effects) against temp directories.
- `samples/Duack.Sample.Core` — the engine-free sample core both heads share: the scripted
  storyline (`StoryController`) and the demo wiring (`SampleAudio`), pure BCL over `src/Duack`.
- `samples/Duack.Sample.Desktop` — MonoGame storyline demo (walk → dialog → battle) over the
  two-directory convention; the storyline/wiring come from `Duack.Sample.Core`, pinned by…
- `tests/Duack.Sample.Dungeon.Tests`, `tests/Duack.Sample.Story.Tests`,
  `tests/Duack.Sample.Crossfade.Tests` — one test project per sample core (references that
  core only; headless, no graphics device), so iterating on one sample's pins compiles just
  that sample.
- `samples/Duack.Sample.Concurrency` — standalone MonoGame example for SFX voice-limiting
  (50-cue burst, global cap 8, on-screen active-voice counter). Feature examples get their own
  project; the storyline samples stay unchanged.
- `samples/Duack.Sample.Web` — BlazorWASM/KNI music + storyline demo (same `Duack.Sample.Core`
  as desktop; story cues play through `WebAudioSfxBackend` (WebAudio `AudioBufferSourceNode`),
  overlapping music while `DuckMixer` dips the mix). Manifest-driven
  (checked-in `audio-manifest.json` from `duackcli scan`); kept out of `Duack.slnx` (CI may lack
  the WASM workload), so build it explicitly.

## Two-directory audio convention

An audio root holds `SFX/` (small one-shot sounds, wav preferred) and `Tracks/` (loops and
songs, ogg preferred) — users never register cue names by hand. `AudioLibrary.ScanDirectory`
classifies live where the filesystem is available (desktop); browsers cannot enumerate
directories, so `duackcli scan` writes the checked-in `audio-manifest.json` web hosts read back
via `AudioLibraryManifestJson` (source-generated, AOT-safe). Classification is
case-SENSITIVE on purpose (`SFX`/`Tracks` and lowercase `.wav`/`.ogg` only): case-sensitive
web hosts 404 on any mismatch, and `duackcli scan` warns about files it therefore cannot load.
The legacy flat layout (`Content/Audio/{name}.ogg|.wav`) remains a working fallback — the
last candidates in `AudioLibrary.CandidatePaths` order, and the exact probe order of
`SoundEffectClipLibrary.CandidateUris` when no library is supplied — so existing flat
content keeps loading unchanged.
## Planning workspace

Durable state lives in files, never in agent memory. A fresh session
orients from these files alone:

- `plan/plan.md`: index of initiatives and phase status. Read this first.
- `plan/<NN-initiative>/overview.md`: the initiative's problem, pinned
  metric, decision/gotcha ID ranges, and cross-cutting caveats.
- `plan/<NN-initiative>/phase-NN-<slug>.md`: the current phase only.
- `design/deferred.md`: parked ideas with reopening conditions. Read
  before proposing any feature.
- `design/experiments/README.md`: the experiment protocol; outcomes live
  beside it, one doc per experiment.
- `design/TODOS.md`: small one-off items that are not being done this
  minute.
- `design/<subsystem>.md`: subsystem design write-ups. Load on demand.
- `CHANGELOG.md`: shipped history only. Read only when asked about
  releases.

Rules of engagement:

- Work that needs sequencing across independently shippable chunks gets
  a plan initiative; `plan/plan.md` states how the plan lane works.
  Anything else is a one-off: do it now, or put it in `design/TODOS.md`.
  Never inline phase content in `plan.md`.
- Features require a real issue. If `design/deferred.md` already contains
  the idea, check its reopening condition before re-proposing it.
- Experiments answer "would this work", not "should we build this". Docs
  live in `design/experiments/<NN>-<slug>.md`, code lives on
  `exp/<slug>` branches and is never merged as-is, and every experiment
  ends Adopted, Parked, or Rejected with evidence in its doc.
- Mark checkboxes and index statuses in the same commit as the work they
  describe. If a state changed but no file changed, it did not happen.
  Unplanned work becomes a new box or a new phase, never quiet widening
  of the ones that exist. Ticking a box also lands its `## Shipped
  notes` line in the phase doc, in the same commit (see Changelog
  discipline). When a good qa verdict on the PR is the gate
  that completes a checkbox, the review pass itself lands a small docs
  commit ticking the box and moving its plan index row, ending with the
  usual `Refs: #<issue>` footer. A checkbox whose acceptance items remain
  open (human listening, samples) stays unticked.
- Commits and branches: Conventional Commits, one change per PR, one
  branch per phase, named after what it implements. CONTRIBUTING.md is
  the human entry and points here; the rule lives in this file.

GitHub issues are an inbox, not state. An initiative records its tracking
issue number in the index row; status and progress never live in issue
comments. A feature request filed as an issue is recorded in
`design/deferred.md` with its reopening condition and closed with a
pointer to that entry. Do not leave wishlist issues open.

Every checkbox names its issue (`- [ ] <step> (#123)`), created before the
work starts. Its title follows Conventional Commits, exactly like a
commit title (`fix:`, `feat:`; a scope may narrow it, e.g.
`docs(audio-core): ...`), and names what the issue ships — never the slice
or phase it belongs to; the plan index row already says which slice, and
AGENTS.md forbids slice names as identifiers. The issue holds the
problem, acceptance criteria and repro; the plan file holds status. End every implementing commit with a
`Refs: #123` footer, so `git log --grep '#123'` lists exactly the commits
behind that box — the set to review, document, or revert when a change
turns out to be a bug or a misunderstanding. Post evidence (review
verdicts, listening results, commit links) to the issue as comments, never
status. Issue templates for work items and bugs live in
`.github/ISSUE_TEMPLATE/`.

After a phase's PR merges, delete what the merge consumed, the way the
branch itself is deleted: the branch (GitHub does it), the git worktree
the phase was worked in (`git worktree remove`, plus its directory if
git leaves it behind), and any scratch files the PR created. A worktree
is per-branch working state, not a record: it does not outlive its
merge. `design/TODOS.md` lines the work closed are deleted, per that
file's rule.

Citations: the durable record is a repo-relative markdown link — the
initiative's `overview.md`, a phase doc, the `D<n>`/`G<n>` decision
lines — never a hardcoded forge URL in planning or decision docs. The issue
number is the cross-artifact key (plan box, `Refs:` footer, changelog
entry): it stays grep-able in git history wherever the repo is hosted,
so plain numbers and relative paths outlive any platform.

Provenance: this workspace is built on the primitives of Interpretable
Context Methodology (ICM: sequence, shelf, catalog; folder structure as
agent architecture, plain files as state). It is not a stock ICM form:
the plan conventions follow FlatRedBall2's public plan workspace, and
the deferred register and experiment protocol are Duack's own. In this
workspace the phase doc serves as the stage contract and its checkbox
tick as the check; every other ICM invariant holds as written. Two
ICM-architect stage-CONTEXT patterns are adopted by citation in
`plan/_templates/phase.md`: the "Do not load" anti-context clause and
the "Check" line naming one concrete checking act per phase.

Walk test you must pass: given only this repo, answer, without any
conversation history: what initiatives are active, which phase is next,
what is blocked and why, and which checkboxes in that phase are still
open. If any answer needed memory, you failed. The scripted portion:
`python tools/plan_check.py` (or `py tools/plan_check.py` where that is
the name) must print `pass`.

When a large plan is handed in as one monolithic file, split it
mechanically with `python tools/plan_split.py <PLAN.md> [--out
<dir>] [--slug A=<slug>] [--force] [--remove-input]` — it writes one
`<slug>/PLAN.md` per `Slice X — Name` section and a shared doc for
everything else — then reshape the result into the initiative shape
`plan/plan.md` defines (`overview.md` plus one phase doc per phase,
statuses from the plan vocabulary). Slugs come from the slice name
unless overridden; generated statuses are `draft` and must be filled
in by hand. It never overwrites existing output without `--force` and
never deletes the input without `--remove-input`. Tool tests:
`python -m unittest discover -s tools/tests`.

Maintainer release notes: `git-cliff --tag <version> <previous>..<version>`
(conventional commits); without the range the notes concatenate every release in
project history.
Release authority is enforced by repository permissions (write access + tag
creation), not by documentation.

## Release bookkeeping

- The changelog's `## [Unreleased]` section accumulates the upcoming version's
  changes; `.github/workflows/release.yml` promotes it into the tagged version's
  dated section on the tag push. A version section is never hand-created before the
  tag, and a shipped release never goes without one - the section's date comes from
  the release tag.
- The `<Version>` in `Directory.Build.props` stays at the last shipped package
  until the release-prep change bumps it. That bump lands before the tag - either
  via `release.ps1` step 3 or in a release-tooling commit the tag then points at -
  because `release.yml` verifies the packed version matches the tag and refuses to
  publish otherwise. `release.ps1` detects an already-bumped version, skips the
  empty bump commit, and tags the current commit, so both paths still tag a commit
  whose packed version matches the tag.
- Release prep also adds the new preview's one-liner to the changelog's `## At a glance`
  index (headline voice, one line, newest first) when it promotes `## [Unreleased]` - the
  same checklist step as the skills' `metadata.duack` stamp, and
  `tools/plan_check.py` fails a released preview section without its index line. The
  README stays the landing page: no version history there.
- The skills' `metadata.duack` stamps name the package version they verify against
  and refresh in release prep, before the tag, to the version about to ship; the
  refresh covers every skill, the ones added since the previous release first.
  `duack-skills/MIGRATION.md` counts breaking changes since the last shipped
  package; the skills changelog records every skill change, additions included,
  naming the additive APIs they ride. Both rules are gated, not trusted: the
  release workflow fails when a stamp does not match the tag
  (`tools/update_skill_versions.py --check`) or when the release carries a "What
  breaks for consumers" entry without a matching MIGRATION section, and
  `tools/plan_check.py` fails a diff that changes public API in `src/` without
  touching `duack-skills/` - the escape is the rule above, stated in the
  changelog entry (`no duack-skills change: <why>`) - or a changed skill with no
  line in the skills changelog. Skills are the per-API documentation; API drift
  without a skills diff is a finding, mechanically caught.

## OpenCode agent

`.opencode/agents/` holds five subagents launched with the `subagent`
tool. They treat this file as their constraint source and never
restate its rules. None of them keeps state in memory: verdicts and
notes land in the PR review or the planning files, re-derivable by a
fresh session (the walk test applies to agents too).

- `qa` - skeptical reviewer, never fixes. Run it on the working diff
  before opening a PR and on any open PR diff before merge.
- `api-reviewer` - the public-API lens, read-only like `qa`. Run it on
  any diff that touches `public` surface in `src/Duack` or the
  adapters; it audits breaking changes, naming and overload
  consistency, AOT/source-gen constraints, XML docs, and
  skills-changelog coupling.
- `refactoring-specialist` - the only agent that edits code.
  Refactors test-first and runs targeted suites only; the unfiltered
  whole-suite run happens once at phase end, not as a reflex.
- `docs-writer` - maps landed changes to `CHANGELOG.md`,
  `duack-skills/`, `docs/` and `README.md` before the shipping PR
  opens.
- `changelog-auditor` - read-only like `qa`, never edits. After the
  `docs-writer` compiles a phase's `## Shipped notes` ledger into
  `CHANGELOG.md`, it reads the ledger against the compiled
  `[Unreleased]` section: every ticked box accounted for, every entry
  traceable to a ledger line or a stated one-off, `internal` markers
  plausible against the diff, no entry the same change written twice,
  every issue number the ledger's. It also reads the
  `duack-skills/CHANGELOG.md` lines against the skills changes they
  summarize, and that every line sits under `## Unreleased` or a
  package-preview section, never a dated one. It reports a pass or a list of
  misses; the fixes are the `docs-writer`'s, never the auditor's.

Use `/pr-review <number>` (`.opencode/commands/pr-review.md`) to run the full loop: `qa` on the
PR diff, independent verification of blocking findings, and a dated verdict posted to the PR
(and its tracking issue) as the evidence record. It reports findings without editing code or
posting a GitHub review unless asked.

Use `/decision <topic>` (`.opencode/commands/decision.md`) to author a contested decision
with structure — problem, reality-test classification, options with code and test evidence,
recommendation — filed in the right place in the plan workspace. Unambiguous placements skip
the record and route straight to the owning surface.

No agent listens to audio: perceptual verdicts (does the crossfade
sound right) belong to a human, while numeric ones (curve shape, dB
depth, tick accounting) are agent-verified.

Plan-phase PR gate: before its checkbox may tick, `qa` reviews the PR
diff against the phase doc, which is the contract. The verdict is
good only when the diff implements exactly the contract, adds no
unplanned scope, carries green targeted tests and its changelog
entry compiled from its ledger lines, and the checkbox and index
status are ticked in the same
commit. Otherwise the verdict is blocked with the failing criterion
and file and line proof, recorded as the PR review. A blocked PR
never ticks its checkbox.

## Build & test
```
dotnet build Duack.slnx
dotnet test Duack.slnx
```

The tool project uses a distinct assembly identity (`AssemblyName duackcli`): naming it bare
`duack` collides case-insensitively with the core `Duack.dll` on Windows, and MSBuild then
silently drops the tool assembly from the test project's references (`CS0103` against a type
that clearly exists). `duackcli` is both the assembly name and the command users invoke
(`ToolCommandName`); the package ID remains `DuackCli`.

To prove the core stays BCL-only, restore into an empty package cache:

```
$env:NUGET_PACKAGES = "$env:TEMP\duack-empty-cache"
dotnet test tests/Duack.Tests
```
