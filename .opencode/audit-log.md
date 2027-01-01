# Audit log

Durable, in-repo record of what each working session shipped, decided, and
verified. It is kept alongside the consumer-facing `CHANGELOG.md` so the
audit trail survives independent of any hosting platform: git history stays
the source of truth, and this file is the readable long-term record (the
copy a self-hosted backup of the repository carries).

Shape, mirroring the main changelog: one `## YYYY-MM-DD` heading per
working day, newest first - the date lives only on that heading, and a
date never appears twice. Keep a Changelog categories (`### Added` /
`### Changed` / `### Fixed` / `### Known Limitations` / `### Internal`)
sit under the date; entries carry no dates of their own. The
consumer-facing summary of a change lives in `CHANGELOG.md`; this file
holds the session-level audit detail (what was touched, what pins it,
what came back). Every review verdict gets a one-line entry here per
`.opencode/commands/pr-review.md`, pointing at the PR comment that holds
the full record.

The entries dated before 2026-12-01 predate this convention. Their
provenance: this repository's history begins 2026-10-16 with the
extraction of the audio mix core out of the upstream game project
(`c87fb62`, "feat: Initialize Duack audio library") - before that date
Duack existed as a smaller integration inside that project, so no
earlier history lives here. The October entries are that
extraction-and-first-week working log, kept as a changelog copy in the
old dated-subsection shape. Their consumer-facing summaries were
recorded under the changelog's `0.1.0-preview.4` section (created in
`ab8a51b`, 2026-10-27, which then deferred per-change detail to this
file), around the release-preparation commits of 2026-10-25/26
(`8718217`, `cda1fd9`, `a074ca1`). They are carried over verbatim,
regrouped under one heading per date, and recategorized against their
content; the dates cross-check against git history.

- **Issue triage closed the sweep's dispatchable work.** #165: the direct-interop
  reader was already implemented on `exp/prerequisite-spikes` (`fb7877d`, JS poller
  + C# `PollDirectPad` with edge detection, pad A/B fires the burst); the remaining
  gate is the maintainer's Chromium run, so it is labeled waiting-on-user with the
  run instructions in a comment. #158/#161: parse/path halves proven in the
  `f414ed2` run; the real-asset remainders (editor-authored `.achj`, KernSmith
  atlas on both heads) are the maintainer's - waiting-on-user with instructions.
  #157 closed as solved (box ticked by merged #163); #160 closed as parked with
  its reopening condition (`design/deferred.md`). #171/#173 stay blocked behind
  those remainders per the dependency rule. Ledger updated (`plan/issue-ledger.md`).

- **qa verdict on PR #195 (release prep: version bump to 0.1.0-preview.7,
  skills restamped, the owed #184 skills-changelog line): good** — head
  `b0b1bd6`, base `master`; release meta only, no library code. All 15 skill
  diffs verified stamp-only; `Directory.Build.props` matches the tag the
  release will carry; `MIGRATION.md` correctly untouched (no breaking
  changes since preview.6). Detail: PR #195 verdict comment.
- **qa verdict on PR #197 (skills-prep gates: release stamp/MIGRATION gate,
  plan_check skill-sync gate, stamp-only exemption): good** — head `5a142c6`,
  base `master`; tooling/docs, no library code. One blocking finding (the
  naming gate false-failed stamp-only restamps — proven against #195's real
  15-file diff) fixed on the branch in `1ad6f04` with pinning tests; two low
  (contradictory docstring, version literal in the workflow) fixed the same
  pass. 121 tool tests OK, `plan_check` pass. Detail: PR #197 verdict
  comment.

## 2026-12-21

### Internal

- **PRs #279 and #281 merged then REVERTED same day, at the maintainer's
  direction** — the hoarde arena sample (07 phase-02 boxes 1-2, #274/#275)
  landed with green CI and good qa verdicts (records: PR comments
  https://github.com/ultimateownsz/Duack/pull/279#issuecomment-7926999611
  and https://github.com/ultimateownsz/Duack/pull/281#issuecomment-7927396509),
  but the maintainer played the merged result and it does not read as a
  survivor's-like - sparse homing waves, manual up-only shots, discrete
  wave-clear pauses. The gameplay shape goes to brainstorm in #282 before
  anything re-lands; the plan index row is Blocked on that brainstorm and
  the phase-02 boxes are unticked. The code stays recoverable from the
  squash commits.

- **PR #291 reviewed (qa good), merge approved** — the dungeon game's game-feel
  core, 07 phase-02 box 1 (#286): verdict at
  https://github.com/ultimateownsz/Duack/pull/291#issuecomment-7929336876;
  31 red-first headless pins, both heads silent by design; the changelog
  line-contract miss (third recurrence this run) resolved in this commit's
  docs pass; the author's exp-branch lane mix-up corrected to a shipping
  branch before review (#290 closed, superseded by #291, same commits).

## 2026-12-20

### Internal

- **qa verdict on PR #256 (the crossfade web head's explicit CI build, #229): good** -
  head `b8eafce`, base `master`; squash-merged on the maintainer's go. Scoped per the
  ruling on #229: the named step compiles the showcase's project by path, and the story
  web head stays out of the step on the same ruling (still compiled as a solution
  member). Both checked-in manifests were already schema 2, so the regeneration half
  retired a stale TODO. Phase-02 lands: 3 of 3 samples in the per-sample layout, the
  deferred register's #231-revert entry is a pointer to the phase, and phase-01 (the
  shared raw-asset contract) unblocks.
- **qa verdict on PR #257 (Mouse & keyboard controls guides, #250 follow-up): good** -
  head `ed57f20`, rebuilt from master's #256 squash with only the guides commit, so the
  withdrawn two-head CI step could not ride along; squash-merged. Both README tables
  and both on-screen legends name the column "Mouse & keyboard" with the click targets
  spelled out.

- **qa verdict on PR #255 (story + concurrency per-sample restructure, #249):
  good** - head `8ea4c2c`, base `master`; squash-merged after the maintainer's
  playable pass on all three moved heads. Pure move: every change tracked as a
  rename, story Game1s at 99% similarity, content byte-identical, CI green on
  the updated solution. The one design call: the phase's shape line wanted the
  mix-state controller and HUD text shared, but both depend on the story
  demo's own types (bus readback via `SampleAudio`, captions over
  `StoryScene`), so they ride with the story core (D20); the shared core keeps
  the BmFont stack. D21 records the maintainer's restructure-first ruling.

- **qa verdict on PR #254 (desktop crossfade head, #250): good** - head
  `09e18fa`, base `master`; squash-merged after the maintainer's playable
  pass. The PR's centerpiece finding: the crossfade skill always documented
  the desktop overlap as both volumes riding the equal-power curve for the
  whole `CrossfadeSeconds`, but the library defaults an un-authored outgoing
  fade to the 0.2s fast ease (a monsterprojectweb dogfood default), so the
  sample never shipped the documented sound - the root cause of four
  playtest rounds (cut, overlap, linear, quarter-window). Resolved by
  restoring the contract: the sample authors `FadeOutSeconds` at the full
  window, the manager midpoint is pinned at 1/sqrt(2), and the skill records
  the precedence chain so the authored fade is known to be required. Stop
  needed an explicit zero fade-out for the same reason (the no-argument
  form inherits the authored fade and turned Stop into a slow fade).
  Checked and clear: phase-02 #250 box ticked with its shipped note in the
  same PR, both changelogs carry the entries, the crossfade core owns its
  focus model and meter math with the shared core keeping the common
  plumbing, and the fake backend's interface-required event raises via a
  `RaiseTrackEnded` helper.

- **qa verdict on PR #236 (initiative 09 plan workspace): good** - head
  `35cab26`, base `master`; one finding, in the PR body not the diff:
  `Closes #232` would have auto-closed the initiative's umbrella tracking
  issue on merge (the plan workspace had only been opened; #232 stays open
  like #156), fixed by editing the body to `Refs` in the same pass. Checked
  and clear: single `### Internal` heading under `[Unreleased]` (no duplicate
  category), no changelog section inside any plan/design doc, all experiment
  docs carry question/criteria/time box with placeholder results, index row
  points at the phase doc with plan vocabulary (`Blocked` naming #240),
  `tools/plan_check.py` pass, `workspace-checks` CI green. No checkboxes
  ticked - the PR opens the initiative, it completes none. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/236#issuecomment-7889502150

- **qa verdict on PR #242 (normalize carries the DUCK role tag): good** - head
  `e4d9afd` (rebased onto the #236 merge after a CHANGELOG conflict, both
  sections kept), base `master`; no blocking findings. Fix re-stamps every
  normalized output from its input's role (reference track included), a
  reserved/unknown value stays untagged, a re-stamp failure throws. Two
  regression tests land with it; CI build-and-test green on the rebased head
  (the #241 red/green gate). Skills-sync clean (cli skill + skills changelog
  line). Issue #241 closed by the merge. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/242#issuecomment-7889581032

- **PR #243 (re-land the CI web-sample build) withdrawn within the hour** -
  the maintainer's revert reason surfaced as the re-landing was in flight:
  `Duack.Sample.Web` is due the per-sample layout refactor (#240 / exp 15)
  and the web page's showcase should be the crossfade sample only, so
  compiling the current web head in CI would churn into the refactor that
  replaces it. The change re-lands with that refactor, against the per-sample
  web head it produces; #229 is blocked on #240's verdict, its reason recorded
  on the issue. Closing comment:
  https://github.com/ultimateownsz/Duack/pull/243#issuecomment-7889711233

- **qa verdict on PR #244 (preview.9 release prep): good** - head
  `ea4bdb4`, base `master`; no blocking findings. Version bump
  `0.1.0-preview.9` on master ahead of the tag (release.ps1 skips its own
  bump), 15 of 15 skill stamps restamped via the tool that owns them, the
  at-a-glance line added so plan_check's released-version check holds after
  promotion, no MIGRATION section (nothing breaks; the gate demands one only
  for "What breaks for consumers" entries). Local gates: plan_check pass,
  update_skill_versions --check pass; CI green. Next: the maintainer's
  `release.ps1 -Version 0.1.0-preview.9` ritual. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/244#issuecomment-7889873195

- **qa verdict on PR #245 (skills changelog promotion keyed on the version):
  good** - head `ff8f3d0`, base `master`; no blocking findings. The
  preview.9 tag's `--skills` promotion wrote a date heading that
  plan_check rejects as a section key, leaving master failing its own
  docs gate; the fix makes promote_skills fold under `## <version>`
  (version-keyed idempotency, --version required, release.yml passes
  it, 24 tool tests green), retitles the live heading to
  `## 0.1.0-preview.9`, and registers the maintainer's release-run
  nullable warnings in design/TODOS.md. Release v0.1.0-preview.9
  itself shipped clean (tag `f9ad072`, workflow success, GitHub
  release Latest). Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/245#issuecomment-7889988529

- **qa verdict on PR #251 (crossfade per-sample layout landing): good** -
  head `189dee5` (docs tick `720e6b0`), base `master`; no blocking
  findings. The exp 15 evidence restructured into a landing change with
  the mock heads, control, and CI smoke excluded; the sample core
  builds clean locally and CI compiles the moved web head with every
  pin green first run. The phase-02 box ticked in the same pass
  (metric: 1 of 3 samples in the per-sample layout). Issue #248 closed
  by the merge. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/251#issuecomment-7891672946

- **qa verdict on PR #252 (desktop crossfade head): good** - head
  `3f8ccb1`, base `master`; no blocking findings. One project inside
  samples/crossfade/, zero core changes - exp 15's claim proven on a
  real engine; CI compiled the new head green and every pin passed. The
  PR also lands the crossfade web sample's schema-2 manifest that the
  #248 landing missed on a stale local evidence ref (the maintainer
  caught it; now byte-identical to the evidence branch tip). No box
  tick, no auto-close: #250's acceptance includes the maintainer's
  playable run; the box and the issue close on that evidence. Verdict
  comment:
  https://github.com/ultimateownsz/Duack/pull/252#issuecomment-7891915838

## 2026-12-18

### Internal

- **qa verdict on PR #226 (initiative 08 close-out bookkeeping): good** - head
  `220bf95`, base `master`; no findings. Plan index rows for phases 03/04 move to
  Landed (all boxes ticked and merged via PRs #212/#217/#219) and the #205/#207
  ledger rows record their closing PRs like #202-#204. plan_check pass; plan/docs
  only; no branch history rewritten. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/226#issuecomment-7854895734

- **qa verdict on PR #225 (README version history): good** - head
  `3d7670c`, base `master`; no findings. One line per released preview (7/6/5/4,
  accuracy verified against each section), release prep owns adding the line with
  the [Unreleased] promotion, and plan_check fails a released preview without one
  (probe rename failed red-first). The audit log's date-keying keeps its stated
  reason: evidence journal, not a consumer diff surface. plan_check pass,
  docs-only. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/225#issuecomment-7853723004

- **qa verdict on PR #223 (changelog entries as headlines): good** - head
  `5192939`, base `master`; no findings. Unreleased slimmed 383 -> 60 lines
  (substance and issue references preserved; docs-only plan entries grouped to
  two one-liners; released previews untouched as history); the style guide and
  AGENTS.md state the headline shape with the three questions kept for the
  writers; the detail lives in the shipped-notes ledgers and this audit log.
  plan_check pass, docs-only. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/223#issuecomment-7853493137

- **qa verdict on PR #221 (skills changelog keyed by preview): good** - head
  `f677447`, base `master`; no findings. The dated sections fold into
  0.1.0-preview.7/preview.6 (entries verbatim, verified against the main changelog's
  release dates); plan_check gains check_skills_changelog_structure (probe date
  heading failed red-first); the changelog-auditor gains the skills-changelog remit
  and release bookkeeping states the Unreleased-to-preview promotion. plan_check
  pass, tools/tests OK. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/221#issuecomment-7853073996

- **qa verdict on PR #220 (plan-ID sweep out of code comments): good** - head
  `d128fee`, base `master`; no findings. Comment-only sweep across 21 files (issue
  references kept, rules stated in words), plus check_no_planner_ids_in_code in
  plan_check verified red-first with a probe (Keys.D1/:D code tokens exempt) and the
  AGENTS.md hard rule. All four suites green, plan_check pass, tools/tests OK. Verdict
  detail: https://github.com/ultimateownsz/Duack/pull/220#issuecomment-7852980422

- **qa verdict on PR #219 (ScanReport, strict gate, machine-readable report): good** - head
  `9f4079e`, base `master`; no findings. ScanReport lands in the core (pure BCL, C9),
  one scan answers manifest + findings via `Library` (D40); AudioDuration moved core-ward
  so the long-SFX finding is CLI-free (D41); scan gains --strict (exit 1 on ambiguity or
  long-SFX, warnings alone still 0, manifest still lands) and --report (ScanReportJson).
  Red-first: 6 core tests red on the missing API, 5 of 6 CLI tests red before wiring;
  all four suites green (537/71/73/41), plan_check pass, CA2014 gate clean. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/219#issuecomment-7852587071

- **qa verdict on PR #218 (README CLI command table catch-up): good** - head
  `0afe2d0`, base `master`; no findings. Docs-only: the command table gains
  tag/untag/skill and the bullets name classification-by-tag and the skill text
  that ships with the binary; every claim matches the shipped behavior from
  PRs #211/#212/#217. plan_check pass. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/218#issuecomment-7852243896

- **qa verdict on PR #217 (convert honors the DUCK role tag): good** - head
  `649752e`, base `master`; no findings. The tag is one more song-set source
  (a track-tagged WAV converts without a playlist entry; planner/SongSet stay
  pure), and a converted OGG carries its source's role tag in the Vorbis
  comment (C6, loadable roles only, warn-not-fail on write). Red-first: 3 of 6
  new ConvertTagTests red before green; all four suites green (525/71/73/41),
  plan_check pass. Also merges master's accidentally stacked [Unreleased]
  changelog sections into one. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/217#issuecomment-7851912623
- **qa verdict on PR #216 (node24 action bumps, #215): good** - head `4ba2ab5`, base
  `master`; no blocking findings. Pin-only diff (12 `uses:` lines + one `### Internal`
  changelog entry); migration notes verified per major against the actions' own repos
  (checkout v5/v6/v7, setup-dotnet v6, setup-python v7, upload-pages-artifact v5,
  deploy-pages v5); no workflow uses the triggers checkout v7 restricts and the Pages
  site ships no hidden files; third-party actions excluded by #215. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/216#issuecomment-7851665083

- **qa verdict on PR #214 (CA2014 raised to a build error): good** - head
  `a59c9e1`, base `master`; no findings. New .editorconfig makes CA2014 an error
  for all C#, verified red-first with a violating probe file before removal;
  AGENTS.md hard-rules gains the no-stackalloc-in-a-loop rule; changelog `### Changed`
  entry records the gate and its verification. All four suites green under the gate
  (525/71/67/41), plan_check pass. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/214#issuecomment-7851532637

- **qa verdict on PR #213 (RoleTagWriter CA2014 hoist): good** - head
  `c190c61`, base `master`; no findings. One-line fix to the #212 code: the LIST
  writer's 4-byte size stackalloc moves out of the field loop, one allocation per
  call, no behavior change (67/67 tools tests, 0 build warnings); same precedent
  as #210. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/213#issuecomment-7851428041

- **qa verdict on PR #212 (tag/untag + skill commands, #204/#206): good** - head
  `329d74c`, base `master`; no blocking findings. Atl.NET stays tools-only; the WAV half
  of RoleTagWriter is a hand-rolled atomic RIFF LIST/INFO rewrite (Atl.NET 8.1.0 drops
  unknown INFO field ids, D30) preserving the data chunk byte-for-byte; the OGG half rides
  Atl.NET's Vorbis comment writer with the playable-duration proxy test. duackcli skill
  prints the embedded cli SKILL.md, version-pinned to the running assembly by a test.
  Final pre-merge pass at head `7fee4c3`: CI green (build-and-test, workspace-checks),
  gates re-run, no new findings; merged on maintainer approval -
  https://github.com/ultimateownsz/Duack/pull/212#issuecomment-7851335267
  Test-first: 8 RoleTagCommandTests + 3 SkillCommandTests red before green; all four
  suites green (525/71/67/41), plan_check pass. Verdict detail:
  https://github.com/ultimateownsz/Duack/pull/212#issuecomment-7850800507

- **PR #209 (the scan duration warning, #202) shipped; qa verdict: good** - head
  `7ddb52c`, base `master`. Header-arithmetic duration reading (WAV chunk sizes, OGG
  page-granule walk for Vorbis and Opus, no decode) behind the named 30 s constant
  `AudioDuration.SfxDurationWarningThreshold`; warning only, never classification.
  Test-first: 14 new tests (synthetic container fixtures, truncation edge caught red),
  `Duack.Tools.Tests` 54/54 and `Duack.Tests` 477/477 green, `plan_check` pass. One low
  finding, no action (a long upper-cased-extension file gets both warnings - both true).
  Full record: PR #209 comment. Phase 01 of plan/08-embedded-track-marks landed; boxes
  ticked with ledger lines, D10/G10/G11 recorded.
- **PR #210 (CA2014 fix on the scan duration reader) shipped; qa verdict: good** - head
  `2f21d68`, base `master`. The WAV chunk walk and OGG page walk in `AudioDuration` no
  longer stackallocate per iteration (loop-invariant scratch buffers, allocated once per
  call); behavior identical, build warning-free, the unchanged 54-test suite green, no
  test needed for a no-behavior-change analyzer fix (reason stated in the changelog).
  Full record: PR #210 comment.
- **PR #211 (the embedded DUCK role tag, phases 02 of plan/08) shipped; qa verdict: good** -
  head `b29724c`, base `master`. The role tag read end to end: RIFF LIST/INFO and
  Vorbis/OpusTags readers (pure BCL, fail-closed), scan classification with the
  precedence chain, manifest schema 2 (entries with role/classified_by/path; v1
  keeps loading), physical-path probing for tagged cues, the published spec
  (the skill's references/role-tag-spec.md, precedence rule first), the audio-library skill with
  the desktop note, and the MIGRATION entry. 47 new red-first tests (525 core
  green, 691 across all suites); the red runs caught the 5-byte DUCK id (D22,
  RIFF INFO ids are 4CCs) and two doc findings fixed in-pass (CS0419 ambiguous
  cref, CS1591 orphaned doc comment). All twelve boxes ticked with ledger
  lines; D20-D23 and G20 recorded. Full record: PR #211 comment.
- **qa verdict on PR #208 (the shipped-notes ledger): good** - head `e08d290`,
  base `master`; the PR was rebased onto the brainstorm session's plan work
  (both sides' changelog entries kept) before the review. No blocking findings;
  one low, no action required (the ledger gate trusts the plan index's status
  text; the existing index checks constrain that vocabulary). The two new
  `plan_check` gates ship with 17 tests (138 pass), no `src/` change, and the
  post-rebase plan tree - including the heavily edited initiative-08 phase
  docs - passes the gates. Full record: PR #208 comment.

## 2026-12-16

### Internal
- **qa verdict on PR #200 (docs(readme): name the handled audio work in plain
  words in the intro): good** — head `e814dc5`, base `master`; docs-only (one
  intro sentence + the changelog entry that re-opens Unreleased after preview.7).
  No findings; the new wording matches the #199 listing candidate. Detail: PR
  #200 verdict comment.

- **qa verdict on PR #196 (changelog heading gate + style-guide move to
  `.opencode/`): good** — head `869ff3d`, base `master`; tooling/docs, no
  library code. One medium finding (the new `check_changelog_headings` gate
  was fence-blind: a `### Fixed` line inside a quoted markdown fence would
  false-fail the docs check - the heading-in-a-fence class
  `tools/plan_split.py` fixed after #22) fixed on the branch in `869ff3d`
  with a pinning unit test; one low (the qa brief's own stale "dated
  subsection" coverage wording) fixed in the same commit. 101 tool tests OK,
  `plan_check` pass. Detail: PR #196 verdict comment.

## 2026-12-15

### Internal
- **qa verdict on PR #192 (docs(design): open experiment 10 - two-worlds
  beatmatch puzzle sample): good** — head `110c787`, base `master`; docs-only
  (experiment doc + changelog entry, issue #191 behind it). Two low findings:
  "Crossfade lab" naming in the positioning section conflicts with the #189
  decision to keep "lab" unclaimed, and the positioning section extends the
  register's four-field template. Detail: PR #192 verdict comment.
- **qa verdict on PR #190 (docs: feature-table rows for voice limiting,
  spatial SFX, mix states, track duration, plus the 1022 px screenshot cap):
  good** — head `1d25128`, base `master`; docs-only. Every API name in the new
  rows verified against `src/` at the reviewed head; the width fix resolves
  PR #189's medium finding. One low finding (double blank line after the
  IMPORTANT callout, inherited from #189) recorded as out of scope. Detail: PR
  #190 verdict comment.
- **qa verdict on PR #189 (docs: describe the crossfade sample as one mix
  across browser Chromium and Gecko (Firefox)): good** — head `de00b28`,
  base `master`; docs-only (README samples table, changelog entry, committed
  screenshot). Two non-blocking findings recorded in the verdict comment: the
  screenshot `width="1420"` exceeds the PNG's native 1022 px (browser upscale
  plus horizontal scrolling on narrow viewports), and a double blank line
  after the IMPORTANT callout. Detail: PR #189 comment (`issuecomment-7752225597`).

- **Upstream KNI gamepad report filed: kniEngine/kni#2787** (by the
  maintainer, after the session's integration was refused createIssue on
  that repo). The two Blazor registration gaps (constructor enumeration
  loop, lazy connect-handler subscribe) are now upstream's; the deferred
  register entry reopens only on that fix landing. Link cross-posted to
  #160.

- **qa verdict on PR #187 (docs: open experiment 09 - LDtk orthogonal maps
  on both heads): good (merge-ready)** — head `cfe416d`, base `master`;
  2 files, docs-only. Experiment 09 opened per the protocol (yes/no
  question, measurable criteria, one-afternoon time box), the LDtk-over-
  Tiled decision recorded with its orthogonal consumer list, isometric
  parked in the deferred register with a reopening condition. plan_check
  pass. Full record: the PR #187 verdict comment.

- **#165 closed (superseded) + qa verdict on PR #186 (docs: record #165
  superseded by the #179 shim workaround): good (merge-ready)** — head
  `1f43208`, base `master`; 3 files, docs-only. Maintainer verified the
  merged crossfade sample (#179) with a real controller on Firefox and
  Chromium, superseding the direct-interop bypass reader; evidence
  posted to #165, which closed superseded. Experiment 08 ended
  Rejected (superseded), deferred register and ledger updated. Upstream
  kniEngine/kni report drafted but not filed: `gh issue create`
  refused (`Resource not accessible by integration`) - the app is not
  installed on that repo; filing is the maintainer's. Full record: the
  PR #186 verdict comment.

## 2026-12-14

### Internal

- **qa verdict on PR #179 (gamepad playability for the crossfade
  sample): good (final, merge-ready)** — head `7f3fcb5`, base `master`;
  23 files +1063/−67. Diff reviewed against AGENTS.md: TDD coverage
  (Sample.Tests, Adapters.Tests, Tests), changelog entries per change,
  pure-BCL core untouched, web-head changes documented in the changelog,
  no secrets, instrumentation stripped. Skill additions reviewed:
  crossfade 9a (browser UI pitfalls) + adapters web-specific concerns
  (clock race, debug runtime). Both checks green; user acceptance on
  Edge and Firefox, Release build. Full record: the PR comment.

- **Issue-queue sweep, PR cleanup pass (orchestrator).** Re-reviewed the moved
  #172 head (`79b9001`): the delta after the `ab24747` pass is one plan-doc
  hunk widening the hoarde-arena paragraph for #171/#173, no plan-state
  claims - pass stands; [re-review comment](https://github.com/ultimateownsz/Duack/pull/172#issuecomment-7709386330).
  Fresh verdicts: #163 good at `d3a59be` (box #157 tick verified against the
  `f414ed2` run evidence; [comment](https://github.com/ultimateownsz/Duack/pull/163#issuecomment-7709418493)),
  #164 good at `7ab8144` (parked gamepad question with reopening condition;
  [comment](https://github.com/ultimateownsz/Duack/pull/164#issuecomment-7709419218)),
  #166 good at `6d94e42` (new experiment 08 + box #165, no widening;
  [comment](https://github.com/ultimateownsz/Duack/pull/166#issuecomment-7709420101)),
  #167 **blocked** at `7428952` - missing `### Internal` changelog entry.
- **#167 fix (orchestrator).** The changelog hunk from `c234e77` had been
  resolved away by the `7428952` master merge; restored the entry at the top
  of the current `### Internal` section in `da0cee1`; `build-and-test` +
  `workspace-checks` green; re-review good at `da0cee1`
  ([comment](https://github.com/ultimateownsz/Duack/pull/167#issuecomment-7711125749)).
- **Merges.** The maintainer merged the five verdict-good PRs (#178, #172,
  #163, #164, #166). #179 remains waiting-on-user (audible/gamepad halves of
  the crossfade sample's browser run). The sandbox refuses `gh pr merge`, so
  merges stay with the maintainer.

## 2026-12-04

### Internal

- **#148 release-notes normaliser: qa verdict good at `8d7a6d2`** - base `master`
  `d3fa0f1` (the merged #147), branch `release-notes-normalizer`, PR #149; one-off
  (no plan phase). Adds `tools/normalize_release_notes.py` between git-cliff and the notes
  guard: drops the reference-less twin of a merge-merged change, collapses exact repeats
  within a section, and spells `ci`/`net8`/`webaudio`/`mono-game` as `CI`/`.NET 8`/`WebAudio`/
  `MonoGame`. Real preview.6 body went from 122 bullets (17 duplicated) to 105 distinct;
  preview.5 body lost nothing live; 87 tools tests and `plan_check` pass. The first review
  attempt died on a usage limit; the retry returned good with no blocking findings (full
  record: the PR #149 review comment).

## 2026-12-03

### Internal

- **#146 release-tooling hardening: qa verdict good at `a063122`** - base `master`
  `2825089`, branch `release-tooling-hardening`, PR #147; one-off (no plan phase). The
  first pass was blocked: the CRLF fix was dead on the CLI path because `read_text`
  normalized line endings before the newline logic ran. Fixed with `newline=""` read and
  write, file-level LF/CRLF pins, and a CRLF-tolerant skills date marker. Also verified
  the guard refuses a lost previous tag and a missing compare link, the notes render
  before the NuGet push, `release.ps1` accepts `### Known Limitations`, and 73 tools
  tests plus `plan_check` pass. Full record: the PR #147 review comment.

## 2026-12-02

### Internal

- **qa + api-reviewer verdicts on PR #139 (`MutedZeroGain` outcome): good, 1
  low finding** - head `7b6f7fd` (landing commit on top), base `master`; low:
  the initiative overview's gap table was empty at the reviewed head, filled by
  this landing commit per the pr-review gate. TDD (red `6329b53` precedes green
  `90e5227`), changelog coverage, BCL purity, the wire/AOT caveat (C2: no
  serialization context), the regression sweep over every `SfxPlayResult`
  consumer, and the skills coupling all checked and clear; CI green (CI run
  46931330399 + docs-check). Full record: the PR comment.
- **qa verdict on PR #142 (mix-state sample initiative resync): good** - head
  `1c1fe07`, base `master`; docs-only, `plan_check` pass verified at the head;
  low finding: no CI record (docs-check did not trigger on the branch and
  workflow dispatch is not permitted from this environment). Full record: the
  PR comment.
- **qa + api-reviewer verdicts on PR #143 (3.5 s crossfade default): blocked -
  CI green record missing** - head `eafdb55`, base `master`; the diff review is
  clean (TDD red/green pair, `### Changed` entry with migration sentence,
  skills coupling, BCL purity), but no CI run exists for the head: the
  pull_request workflows did not trigger and `workflow_dispatch` returns HTTP
  403 from this environment, so C1's rule (CI is the record, never a local
  assumption) fails. Flips to good when CI registers green. Full record: the
  PR comment.
- **qa re-pass on PR #139 (zero-gain outcome): good, 2 low findings, both
  addressed in the same pass** - head `2b84f7d` re-derived after the master
  merge; the phase doc's actual pinned-metric record landed and the truncated
  #142 line above completed. Full record: the PR comment.

## 2026-12-01

### Internal

- **qa verdict on PR #130 (the skills version-stamp updater): good, 2
  findings** — head `e7612d0`, base `master`; a medium non-atomic failure
  path in `update()` (a StampError mid-loop leaves earlier skills restamped
  on disk — repro'd on a scratch tree) and a low Windows newline-translation
  churn from `write_text` defaults (repo-committed content unaffected,
  `.gitattributes` normalizes). TDD, changelog coverage, architecture, and
  scope all clear; suites 11/38/plan_check green. Full record: the PR
  comment on #130.
- **qa re-pass on PR #130 after the atomicity fix: good, no open findings** —
  head `1eb5695`; both findings from the first verdict fixed test-first
  (no-partial-write pinned by `test_failed_run_leaves_every_file_untouched`,
  line endings pinned by `test_rewrite_preserves_crlf_line_endings`, which
  also caught the frontmatter pattern dropping a CRLF line's `\r` — fixed).
  Suites 13/40/plan_check green. Full record: the PR comment on #130.
- **qa final verdict on PR #130: good — ready to merge** — head `232820b`,
  base `master`; both earlier findings hold fixed, suites 13/40/plan_check
  green, real-tree no-op and dry-run verified, diff surface unchanged
  (5 files, no `src/`). One accepted limitation recorded: no downgrade guard
  (an older target version rewrites stamps down without complaint), left as
  a human decision per D42. Full record: the PR comment on #130.
- **The vNext plan workspace is converted into `plan/` and resynced with the
  shipped code (#128).** The retired `docs/plans/vnext/` per-feature tree
  became the `plan/01-vnext/` initiative (overview plus one phase doc per
  feature, decisions renumbered into stable D/G blocks); voice concurrency,
  2D spatial, user buses, bus unification, and named mix states read Landed
  against the code at HEAD, the build-time effects experiment reads Blocked
  with its Gate 0 blocker, and the never-landed mix-state acceptance is
  filed as #127. qa verdict on the PR: good, one finding (a stale
  `REVIEWS.md` pointer in `/pr-review` step 5) fixed in-head at `5ffaa50`;
  the full record is the PR comment. Verification: `python
  tools/plan_check.py` -> pass; tools tests 27 OK.
- **This audit log is restructured to the current changelog shape** (one
  date heading per day, categories beneath it), replacing the old
  `## Unreleased` + dated-subsection copy of the changelog; the historical
  October entries keep their original dates and wording. Companion changes
  riding the same session: `duack-skills/CHANGELOG.md` merges same-date
  entries under one date heading (the release workflow's promote step
  creates exactly one dated section per release, so the two hand-dated
  2026-11-30 headings were drift), and `duack-skills/MIGRATION.md` moves
  its old-to-new pairs into a Before / After / Issue table.
- **qa verdict on PR #129 (the restructure): good** — head `8a09b56`, base `master`;
  no blocking findings; `plan_check` pass, tools tests 27 OK, all 30 October
  batches preserved exactly once, the release workflow's skills-changelog
  promotion unaffected. Full record: the PR comment on #129.
- **qa re-pass on PR #129 after the provenance note: good** — head `bfea0f0`;
  script-checked content fidelity (all 556 historical content lines survive
  verbatim, only the 8 old header-boilerplate lines replaced), unique date
  headings, every preamble claim verified against git history
  (`c87fb62`, `ab8a51b`, `8718217`, `cda1fd9`, `a074ca1`), MIGRATION table
  rows match the original seven pairs. Full record: the second PR comment on #129.

## 2026-10-23

### Added

- **NuGet publishing metadata and release workflow.** The three shipped packages (`Duack`,
  `Duack.MonoGame`, `Duack.KNI`) now carry the MIT license expression, an embedded README, and
  portable symbols (`.snupkg`); a new `.github/workflows/release.yml` builds, tests, packs, and
  pushes all three to nuget.org on a `v*` tag (or manual dispatch) and creates a GitHub Release.
- **CLI loudness normalization (`duackcli normalize`).** New command measures each WAV track's RMS and
  peak loudness, reports the loudest track, and writes gain-normalized WAV copies (matching every
  track to the loudest track's RMS) so crossfades and playlists play at equal loudness without
  re-encoding. Supports `--out`/positional out dir, `--config` and `--write-config` to refresh the
  build-only `tracks` loudnorm targets. Pure helpers live in `LoudnessAnalyzer` (plus
  `LoudnessMeter`/`Loudness`/etc. aliases) in `tools/DuackCli`. Aliases: `loudness`, `analyze`,
  `analyse`, `measure`, `loudnorm`.

- **Samples stop the previous SFX before playing the next.** `ApplyFrame` now calls
  `_sfx.Stop()` / `_sfx?.Stop()` immediately before every `_sfx.Play(...)`, so a long
  one-shot (e.g. a dialog cue) can never bleed into the next cue or screen.
- **Samples crossfade the overworld out during battle intro.** On `BattleStartCue`, the sample
  starts crossfading overworld→battle over `BattleIntroSeconds` (1.2 s) so the overworld is
  already gone by the time the battle screen appears; other music switches hard-stop the
  previous track before fading the new one in.
- **Samples hard-stop the previous track on a scene switch.** `ApplyFrame` now calls
  `_manager.Stop()` before `_manager.Play(...)`, so the old track is never heard fading out on
  the new screen; the incoming track then fades in from silence over 0.8 s. (Desktop and web.)
- **Faster fade-out on scene switches.** The prior track fades out over a short fixed
  window (~0.2 s) while the incoming track fades in over its configured duration, so the new
  track is heard immediately and the old track is gone quickly (desktop overlap and web sequenced).
  Samples use `fadeInSeconds: 0.8f` on scene switches. Regression tests:
  `Overlap_transition_fades_out_the_prior_track_faster_than_it_fades_in_the_new_one` and
  `Sequenced_transition_switches_to_the_new_track_before_the_fade_in_completes` (verified red
  by forcing the slow fade-out back, 2 failures).
- **Scene switches now fade.** `MusicManager` transitions (overlap and sequenced) use the incoming
  track's fade-in duration (`_fadeInDurationOverride ?? CrossfadeSeconds`) instead of always
  `CrossfadeSeconds`, so `Play(..., fadeInSeconds:)` and per-track `FadeInSeconds` now shape
  scene switches too — the prior track fades out while the new track fades in. Samples pass
  `fadeInSeconds: 0.8f` on scene music switches (in addition to 1.0f on the initial play).
- **Samples use the new fade-in on first play.** Both desktop and web samples now start the
  overworld track with `Play(..., fadeInSeconds: 1.0f)` instead of an instant start.
- **Wired fade durations into the first-play fade-in.** `Play(playlistName, fadeInSeconds)` and a
  track's `FadeInSeconds` now drive the duration of the initial silence-to-full ramp on both
  overlap (desktop) and sequenced (web) backends (`_transitionDuration`); previously the value
  was stored but ignored. `Stop` already honored `fadeOutSeconds` / `FadeOutSeconds`.
  Regression tests: 6 new cases in `MusicManagerFadeTests` (explicit and per-track fade-in
  duration, per-track fade-out duration on stop) verified red by forcing `_transitionDuration`
  back to `CrossfadeSeconds` (4 failures) then green after restore.
- **Fixed CS8604 nullable warning in `MusicManager.Update`.** `desired` is now pattern-matched
  (`is not null`) so the compiler tracks non-null before `BeginTransition(desired)`; no behavior
  change.
- **Web sample now uses SFX pitch effects.** `ApplyFrame` mirrors desktop: hit cues draw from the
  `MarbleBag<string>` and `frame.Pitch` is forwarded to `SfxManager.Play` (was hardcoded 0f/1f),
  so WebAudio one-shots vary pitch like the desktop sample.
- **Tests pinning fade-in/fade-out behavior.** Added `tests/Duack.Tests/CodeOnly/MusicManagerFadeTests.cs`
  (7 cases: stop fade-out ramps to silence then stops on both overlap and sequenced backends,
  immediate stop when no duration, play fade-in starts at silence and ramps to full on both backends,
  plus per-track and builder fade-duration carriage). Verified red by temporarily disabling the
  fade-out path (2 failures) then green after restore. No production code changed.
- **Fade in/out support for music playback.**
  - Added `Play(string playlistName, float? fadeInSeconds = null)` and `Stop(float? fadeOutSeconds = null)` to `MusicManager` (formerly `MusicDirector`).
  - `PlaylistTrack` now supports per-track `FadeInSeconds` / `FadeOutSeconds`; `MusicManager` applies them automatically. `PlaylistConfigBuilder.Track(...)` accepts optional fade durations.
  - Fades use the equal-power curve; fade-in on play and fade-out on stop work across both overlap (desktop) and sequenced (web) backends.
  - Updated skills (`playlists`, `crossfade`) to document the new API.
  - Pins: full test suite passes.


## 2026-10-22

### Added

- **Gain, fade up/down, and gain reduction audio terminology in code.**
  - Added `Gain` static class (`ToAmplitude`, `ToGain`, `FromSlider`, `ToSlider`) and `VolumeCurve.ToGain` for mixer knob / fader law terminology alongside volume sliders.
  - Added studio verb aliases to `MusicTransitionSequencer`: `BeginFadeUp()`, `BeginFadeDown()`, `IsFadingDown`, `MusicFadePhase.FadingUp`, `MusicFadePhase.FadingDown`.
  - Added `GainReduction` and `Attenuation` properties to `DuckMixer` and `MusicManager` to read the metered gain reduction applied to the music bus.
- **Studio and sound engineering terminology mapped across documentation and skill guides.**
  Documented the mapping between Duack's concepts and native professional audio / digital console /
  sampler / studio engineering terms across `duack-skills/`: sidechain compressors (`DuckMixer` duck
  sources), envelope parameters (attack, hold, release), compressor ratio ($n:1$) and gain
  reduction / attenuation, digital console scene memory / snapshot states (`Context`), stereo master bus /
  2-mix fader (`MasterVolume`), monitor level / monitor chain (`PlayerSettings`), fader law (`VolumeCurve`),
  round-robin cycling (`MarbleBag<T>`), and one-shots / cues.
- **`duackcli convert` now passes pre-encoded `.ogg` files through.** A content directory may hold a
  cue that ships no WAV master (only an already-encoded OGG). There is nothing to encode, and
  dropping the file would lose the cue entirely, so `convert` copies such a file into the output
  verbatim; an output that already holds a newer copy of the same file is left alone. The summary
  line gained a `copied=<n>` counter next to `converted=`. This is what lets a build pipeline
  point the CLI at a whole `SFX/` or `Tracks/` directory and get a complete OGG set back, without
  the caller re-implementing the copy step. Pins: `Convert_copies_a_pre_encoded_ogg_through`,
  `Convert_keeps_a_newer_ogg_output_instead_of_copying_over_it`.

### Changed

**code-only**

- **Code-only: the JSON wire format moves to the provisional `Duack.Config` package.**
  The mix is authored in C# via `AudioConfigBuilder` / `PlaylistConfigBuilder` (the core API).
  `AudioConfigJson`, `PlaylistJson`, the snake_case source-generated serialization contexts, and
  `AudioConfigBuilderJsonExtensions.WithPlaylists` move to the new `src/Duack.Config` project. The
  core (`src/Duack`) no longer exposes `AudioConfig.Parse/TryParse/Serialize/Load/TryLoad/Save`
  or `AudioConfig.OpenStream`; it keeps `AudioConfig`, `MusicConfig`, `SfxConfig`, `DuckSourceConfig`,
  `TrackConfig`/`LoudnormConfig`/`CompressConfig`, `ExtensionData` and `[JsonExtensionData]` for
  unknown-section preservation, and `Sanitize()` only. JSON round-trip tests live in
  `tests/Duack.Config.Tests`; the core suite (`tests/Duack.Tests`) runs with no `Duack.Config`
  reference and stays pure BCL (proven against an empty NuGet package cache). `Duack.Config` is
  `IsPackable=false` in this preview (consumed by project reference by the tooling and consumers
  that need file I/O). The CLI and samples now reference `Duack.Config` explicitly. AGENTS.md and
  README reframe the library as code-first with JSON as a secondary/provisional door.
- **The sample embeds playlists via the JSON extension method.**
  `SampleAudio.BuildConfig` now calls `WithPlaylists(playlists)` through `Duack.Config`'s
  extension; the desktop sample prints the serialized playlists via `PlaylistJson`.

### Fixed

**sfx cue variation applied by the director**

- **`SfxManager` now applies `SfxConfig.CueVariation`; the game no longer resolves it in its own
  facade.** Symptom: the per-play cue jitter was advertised end to end (`AudioConfigBuilder`
  `WithMusicCueVariation` / `WithSfxCueVariation`, `CueVariation`, `CuePlay`) but the SFX half of
  the bargain never reached playback - only `MusicManager` applied music cue pitch
  (`NextCuePitch()`); `SfxManager` ignored `SfxConfig.CueVariation` entirely. The consumer
  worked around it by resolving the jitter in its `Sfx` facade (`Sfx.ResolveCue`) and forwarding
  concrete pitch/volume. Fix: `SfxManager` takes an optional `SfxConfig` (default `null`) and
  resolves a `CuePlay` on every play - jitter pitch added on top of the caller's pitch (clamped to
  the engine's [-1, 1] range), jitter volume scaling the caller's volume - then composes master ×
  bus as before; a null config keeps the caller's values untouched. The game facade is now a pure
  forwarder (`Sfx.Play` hands base values to the director), and the game passes
  `sfxConfig: _config.Sfx` when constructing the director. Pins: `Sfx_cue_variation_applies_pitch_jitter_per_play`,
  `Sfx_cue_variation_adds_jitter_on_top_of_an_explicit_per_play_pitch`,
  `Without_sfx_cue_variation_the_cue_plays_at_its_base_pitch_and_volume` (core) alongside the
  unchanged passthrough and bus-composition tests.


## 2026-10-19

### Added

**duck diagnostics + hot-reload reload**

- **`MusicManager.DuckSources` / `MusicManager.ReloadDuckSources()`**: the director now exposes the
  live duck-source snapshot (`IReadOnlyList<DuckSourceView>`, delegating to `DuckMixer.Sources`) and
  a one-call reload of the sources currently in `MusicConfig.DuckSources`, delegating to
  `DuckMixer.ReloadSources`. Consumer migration needs both: its automation
  surface reads `.Duck.EffectiveRatio` / `.Duck.Sources` off a central mix object it no longer owns,
  and its hot reload mutates the duck-source dictionary in place and must re-apply it without
  tearing down the director. Pins: 2 new tests (`ReloadDuckSources_preserves_active_state_and_applies_new_params`,
  `DuckSources_exposes_live_state_for_diagnostics`).

**README + WP6 migration step**

- **`README.md`** — project landing page: positioning statement, "why Duack exists"
  (MonoGame issues #5472 / #6153 / #6828), code-first quickstart, music-context OBS
  framing, feature list, scope boundary, and install line. Documents the preview
  release channel.
- **The consumer's BlazorGL head now directly references `Duack.KNI`** (WP6 step 2):
  the browser head gets its own explicit project reference to the KNI adapter, in
  addition to the transitive one through the consumer's shared KNI project, so the head
  declares its adapter dependency directly.

**agent skills documentation**

- **Agent Skills for Duack features**: added topic skills under duack-skills/ (the single
  source of truth) following the agentskills.io format, documenting how to use Duack's
  features: udio-engine, crossfade, ducking, playlists, sfx-variation,
  player-settings, udio-library, config, dapters, cli. The duack-getting-started
  skill was merged into udio-engine to avoid overlap. Skill names no longer carry a
  duack- prefix; the containing directory (duack-skills/) groups them, matching the
  FlatRedBall2 
rb-skills/ convention: duack-skills/ is the single committed source of
  truth and consumers copy it into .claude/skills/ (or their tool's location) manually,
  exactly as the FlatRedBall2 README describes. Each skill is a single SKILL.md with YAML
  frontmatter (
ame, description) and focused instructions/examples. No production code
  changed; documentation only.

**crossfade documentation**

- **Added `docs/Crossfades.md`**: comprehensive guide covering sequential crossfades between
  any number of tracks, desktop (overlap) vs web (sequenced) backends, playlists for automatic
  sequencing, ducking during transitions, the two complementary patterns (hard reset via
  `ReleaseDucks()` vs natural gate via `IsDuckReady()`), scene transitions in practice, and
  the full API quick reference.
- **Added `.claude/skills/duack/` and `.claude/skills/duack-crossfades/`**: agent skills
  (SKILL.md with YAML frontmatter) mirroring the markdown documentation for agent consumption.
  Skills are easier to update than static docs since the library is in preview (0.x) and the
  documented surface may change between releases. Each skill has `name` and `description`
  metadata for agent discovery.

**WebAudio SFX backend**

- **WebAudio SFX backend** added to `Duack.KNI` — one-shot cues now play through WebAudio
  alongside music on the web sample. The previous "no web sfx backend" limitation is resolved
  for the web sample; SFX still require a user gesture (boot-screen click) before audio plays
  due to browser autoplay policy.

### Changed

**master bus**

- **Master bus (three-bus terminology)**: the composition chain is now
  `master bus x bus volume x context x duck x player settings`, with the master entering
  once at the top. `MusicManager` takes a `masterVolume` parameter (default 1) and
  multiplies it into the music composition; `SfxManager` takes `masterVolume` and
  `sfxBusVolume` and composes them into the per-play SFX volume. Both directors expose
  the buses as live get/set properties, so a settings slider applies on the next
  frame/play without rebuilding the director (same liveness the music bus already had
  through its config reference). `PlayerAudioSettings`
  gains a persisted `MasterVolume` (default 1 = full volume, backward compatible: a blob
  saved before this change has no `master_volume` key and deserializes to full volume).
  `PlayerSettings.ApplyOverrides` layers the saved master over the authored one, and
  `InMemoryPlayerSettingsStore` copies it. Duck sources target the music bus, under the
  master. Pins: 13 new tests (music composition, SFX composition, runtime bus changes,
  player layering, persistence round-trip, backward compat). No behavior change when
  master = 1.
- **Bus terminology and positioning docs**: README gains a "Buses" section (three default
  buses, the composition chain, ducks under the master), the FMOD/Wwise positioning note
  (Duack replaces ad-hoc indie audio code, not middleware), and the "No UI, ever"
  extensibility-boundary wording (the CLI is the first-party plugin surface).
  `audio-engine`, `player-settings`, and `ducking` skills updated to match. Also fixed
  the README/skill quickstarts that showed a non-existent `AudioConfigBuilder.Create()`
  lambda API — the real builder is `new AudioConfigBuilder()` with flat `With*` methods
  (verified against `src/Duack/AudioConfigBuilder.cs`).

### Fixed

**zero-hold duck pulse latched on forever**

- **A pulse with a resolved hold of 0 stuck the duck on permanently.** Symptom: every sound effect
  plays through `SfxManager.Play`, which calls `MusicManager.Pulse("sfx")` with no explicit hold -
  so the hold comes from the `sfx` duck source's `hold_seconds`. With the shipped `hold_seconds: 0`,
  `DuckMixer.Pulse` set `IsActive = true` and left `PulseRemaining` at 0, and `Update` only releases
  a source while `PulseRemaining > 0`. The duck therefore never released: music stayed at the ducked
  ratio for the rest of the session (only a scene switch's `ReleaseDucks()` or `ReleaseAll()` cleared
  it). Reproduction: `mixer.SetSource("sfx", ratio 0.3, hold 0); mixer.Pulse("sfx"); mixer.Update(0.016f)`
  used to leave `EffectiveRatio` pinned at 0.3 with `IsActive` true. Fix: a zero-hold pulse is a
  no-op - it neither ducks nor cancels an explicit `Set(name, true)` hold, since "duck and release
  immediately" is audible-free anyway once the frame's easing runs. Pins:
  `Zero_hold_pulse_is_a_no_op`, `Zero_hold_pulse_leaves_an_explicit_hold_alone` (the pre-existing
  `Pulse_holds_then_releases` / `Pulse_with_explicit_hold_overrides_config` cases are unchanged).
- **`PlayerSettings.ApplyOverrides` dropped the authored cue variation.** Symptom: an authored
  `Music.CueVariation` / `Sfx.CueVariation` (the per-play pitch/volume jitter that makes repeated
  hits and footsteps not sound machine-gunned) vanished as soon as a player had saved any volume
  setting, because `ApplyOverrides` rebuilds `MusicConfig`/`SfxConfig` from the saved blob and
  carried over only master/crossfade/contexts/duck sources/tracks/extension data. Cues played dead
  flat for those players only. Reproduction: author both cue variations, `store.Save(new
  PlayerAudioSettings { MusicMasterVolume = 0.25f })`, then `ApplyOverrides(authored, store)` -
  `effective.Music.CueVariation` used to be null. Pins:
  `ApplyOverrides_preserves_authored_cue_variation`, `ApplyOverrides_leaves_cue_variation_null_when_none_is_authored`.

**duck release on scene switch**

- **Fixed delayed ducking on scene switch**: when transitioning between scenes (overworld→battle),
  any lingering duck from the previous scene's SFX (e.g., a dialog cue still playing) was bleeding
  into the incoming track's crossfade, making the ducking feel delayed. Added `DuckMixer.ReleaseAll()`
  and `MusicManager.ReleaseDucks()` to immediately reset all duck sources (no easing tail) on scene
  switches. Both desktop and web samples now call `ReleaseDucks()` when `frame.SceneChanged` is true
  OR `frame.Music` is not null (covers the BattleStart cue, which has no Music switch but is still
  a scene change that should release any lingering dialog duck).
  Also added `DuckMixer.IsReady()` / `MusicManager.IsDuckReady()` for callers that prefer to gate
  the visual scene change on natural duck recovery instead of an immediate reset. Two complementary
  patterns for consumers:
  1. **Hard reset** — call `ReleaseDucks()` on scene switch; duck recovers instantly, visual changes
     immediately. Best when you want the incoming track at full volume from frame one.
  2. **Natural gate** — skip `ReleaseDucks()` and gate the visual transition on `IsDuckReady()`;
     the duck eases back over its release tau, and the visual changes once it has recovered. Best
     when you want to preserve the duck's smooth release curve.
  Pins: `DuckMixerReleaseTests` (2), `DuckReadyTests` (3: ready when unducked, recovers after
  release, immediate after ReleaseAll).

**crossfade reset on Play**

- **MusicManager.Play() now triggers transition immediately**: `Play()` calls `Update(0f)` after setting the
  playlist, so the crossfade starts on the same frame instead of waiting for the next `Update()` call.
  This ensures the audio track plays right after the last action in the previous scene. Pins:
  `MusicManagerPlayResetTests` (1: Play triggers immediate transition).

**ConfigScaffolder nullable fix**

- **ConfigScaffolder.cs**: Fixed nullable warning CS8604 on line 35 (`tracks[key]` where `key` was inferred
  as `string?`). Added null-forgiving operator (`key!`) since the keys are already filtered by
  `Where(key => !string.IsNullOrEmpty(key))`. No behavior change.

**SFX stopAll iteration fix**

- **Fixed `stopAll()` in webaudio-sfx.js**: The `for...of` loop iterated over the live
  `playingSources` array, but `source.stop()` triggers `onended` which splices the array during
  iteration, causing some sources (e.g., the long dialog cue) to be skipped and keep playing into
  the next scene. Now iterates over a copy (`[...playingSources]`) and clears the array at the
  end, ensuring all one-shots are stopped before the next audio track begins.
- **Faster duck recovery in sample config**: Reduced `HoldSeconds` (0.4→0.15) and `ReleaseSeconds`
  (0.35→0.1) in `SampleAudio` so the music ducks briefly and recovers quickly, preventing SFX
  overlap with the next audio track. Updated `SampleAudioTests` accordingly.


## 2026-10-18

### Added

**two-directory audio convention**

- **Two-directory convention with no registration**: an audio root holds `SFX/` (small
  one-shot sounds, wav preferred) and `Tracks/` (loops/songs, ogg preferred); dropping a
  file in is all it takes. `AudioLibrary` (core, pure BCL) classifies relative paths
  (`FromFiles`) or scans the layout live (`ScanDirectory` — missing subdirectory is an
  empty side, missing root throws), exposes sorted/deduped `Sfx`/`Tracks` cue names,
  `IsSfx`/`IsTrack`, ordered `CandidatePaths` (owning directory first, legacy flat
  `{name}.ogg|.wav` fallback last — existing flat content keeps loading unchanged),
  `ToPlaylist`, and `BuildPlaylists` (one looping single-track playlist per track plus the
  bag-shuffled `music` playlist; name collision throws, empty library yields no playlists,
  per-track contexts via `ContextForTrack`). Classification is deliberately
  case-SENSITIVE (`SFX`/`Tracks`, lowercase extensions only) — case-sensitive web hosts
  404 on any mismatch. Pins: `AudioLibraryTests` (21).
- **`AudioLibraryManifest` + `AudioLibraryManifestJson`** — the checked-in
  `audio-manifest.json` web hosts read at runtime (browsers cannot enumerate
  directories): snake_case (`schema_version`, `sfx`, `tracks`), source-generated (AOT
  safe), missing stamp reads as current, a future stamp is preserved not downgraded,
  unknown fields survive a load→save cycle, explicit null lists normalize to empty,
  malformed JSON throws `JsonException`. `AudioLibrary.ToManifest`/`FromManifest`
  round-trip. Pins: `AudioLibraryManifestTests` (9).
- **`ISfxBackend` + `SfxManager`** (core) — cue-name one-shot playback with automatic
  music ducking: a successful play pulses the music director's duck source (config hold),
  while unknown cues and backend refusals report false and never duck. `PlayNext` draws
  from a `MarbleBag<string>` (no back-to-back repeats). Pitch passes through in engine
  units, so "same sound, differently pitched" is one call. Pins: `SfxManagerTests` (8).
- **`SoundEffectSfxBackend`** (Duack.MonoGame) — the MonoGame `ISfxBackend` over
  `IAudioClipLibrary`: non-looping instance per cue, pitch/volume clamped to engine
  ranges, finished instances reaped on the next play, `Dispose` stops everything.
  `SoundEffectClipLibrary` gains an optional `AudioLibrary` so its probes follow
  `CandidatePaths` order, with the exact legacy flat order when omitted (pure
  `CandidateUris` helper pins both). KNI is untouched (web stays music-only). Pins:
  `SoundEffectSfxBackendTests` + `SoundEffectClipLibraryTests` (9).
- **`duackcli scan <audioRoot> [--out <file>]`** — writes `<audioRoot>/audio-manifest.json`
  (or `--out`) from the two-directory layout; exits 1 on a missing root; warns (without
  failing) about files the loader can never open (wrong type or upper-cased extension).
  Pins: 5 CLI end-to-end cases in `CliTests`.
- **Samples rebuilt around the convention.** Desktop is now a scripted Pokémon-style
  storyline (walk → notice → dialog → battle → loop) driven by the pure, headless-pinned
  `StoryController` (new `tests/Duack.Sample.Tests`, 11 cases: scene transitions, emitted
  cue names pinned as literals against the shipped files, seeded `MarbleBag<float>` hit
  pitches, Space/R handling): `AudioLibrary.ScanDirectory` + `BuildPlaylists` wire scene
  music by track name, all cues play through `SfxManager` (auto-duck), hits vary pitch
  from one `hit.wav`, the top strip visualizes `DuckRatio`. The web sample is
  manifest-driven music-only: it fetches the checked-in `wwwroot/Content/Audio/audio-manifest.json`
  (generated by `duackcli scan` against its own `Tracks/`), rebuilds the same `AudioLibrary`,
  and shows one button per track plus the `music` shuffle playlist and a duck-pulse
  button. Desktop content restructured to `SFX/` (4 wav) + `Tracks/` (3 ogg); the WAV
  masters moved to a gitignored `_masters/` (regenerate the OGGs with
  `duackcli convert _masters Content/Audio/Tracks --all`). Docs: both sample READMEs,
  `AUDIO_ATTRIBUTIONS.md` (real audio sourced from the upstream game ships in the samples, with
  the per-file source table kept in the game repo), tools README (`scan`).
  Verified: `dotnet test Duack.slnx` green (355 tests across 4 suites), desktop + web
  samples build clean.
- Core additions are backward compatible: existing consumers keep the
  flat `Content/Audio` layout working through the preserved candidate fallback and are
  unaffected until they opt into `AudioLibrary`/`SfxManager`.

**shared sample core**

- **`samples/Duack.Sample.Core`** — the engine-free sample core both heads now share, so
  desktop and web play the *same* storyline and the *same* mix by construction (decision:
  desktop stays MonoGame, web stays KNI; the demo logic is shared, not the engine):
  `StoryController`/`StoryScene`/`StoryFrame` moved here from the desktop sample (namespace
  `Duack.Sample.Core`, behavior unchanged — the 11 pinned cases in `Duack.Sample.Tests` follow
  it), plus **`SampleAudio`** — the wiring that was copy-pasted in `Game1` and `Index.razor`:
  `BuildPlaylists` (battle→`Battle`, everything else→`Overworld`) and `BuildConfig` (masters
  0.8/0.8, contexts, `sfx` duck source 0.3/0.06/0.4/0.35, 1.2 s crossfade). Pins:
  `SampleAudioTests` (5: playlist shape, context mapping, sfx-only library, config values,
  playlist embedding).
- **The web sample now runs the scripted storyline** (previously music-only buttons): "Start
  story" doubles as the browser user-activation gesture and begins the overworld track; the
  shared `StoryController` advances on the existing render-loop timer, "Advance"/"Restart"
  mirror Space/R, and scene music switches crossfade through `MediaPlayerMusicBackend` exactly
  as desktop crossfades through `SoundEffectMusicBackend`. Story cues surface as `sfx`
  duck-pulse + a cue readout (the `Duack.KNI` no-sfx-backend limitation below) using the same
  duck source and configured hold as desktop's `SfxManager` auto-duck, so the mix reacts
  identically; scene/dialog/round/HP state renders from the shared controller. The manual
  per-track buttons and duck pulse stay for direct exploration.
- `Duack.Sample.Tests` now references `Duack.Sample.Core` instead of the desktop sample
  project (no MonoGame package flows into the headless suite anymore), and the desktop
  sample references the core. Verified: full suite green (360 tests across 4 suites), desktop
  and web samples build clean (`dotnet build` with `-c Release`).
- No production (`src/`) code changed in this step; the razor page is UI glue over the
  pinned core, so it carries no direct test (the shared behavior lives in
  `StoryController`/`SampleAudio`).

### Changed

**sample polish + probe cleanup**

- **Cleanup**: removed the scratch `samples/probe2` project and `samples/Duack.Sample.Web/Probe.razor`
  left over from the Razor `@onclick` generation investigation (they were never part of the
  solution and are not referenced anywhere).
- **Core: `ISfxBackend.Stop()`** (additive) — stops every one-shot the backend is playing
  (a hard cut). Implemented in `SoundEffectSfxBackend` (stops + disposes all instances) and
  exposed through `SfxManager.Stop()`. Used by the desktop sample to cut the long dialog cue
  when the battle-start sting plays, so it cannot bleed into the battle scene.
- **Fixed: `OggPcmWav.Decode` overflow on larger Vorbis streams** — `NVorbis.TotalSamples` is an
  estimate for some files (overworld.ogg reported fewer frames than it actually contains), so
  the fixed-size PCM buffer overflowed with "Index was outside the bounds of the array" and
  the track silently failed to load — which is why the battle→overworld crossfade never played
  (the overworld clip was null and `PlayTrack` returned early, leaving the battle track
  running). The decoder now grows the buffer on demand and rewrites the RIFF header with the
  actual decoded length, so any Vorbis stream decodes regardless of how accurate
  `TotalSamples` is.
- **Core: `SfxManager.Play(..., duck = true)`** (additive, default true) — lets a caller
  play a cue without pulsing the music duck source. The desktop sample uses `duck: false` for
  the fainting hit (which also switches the scene to overworld), so the cue can no longer
  suppress the crossfade back to the overworld track; the web sample mirrors this by skipping
  the duck pulse on cues that carry a `Music` switch.
- **Sample: removed the marble-bag pitch variation from battle hits** — the ±0.3 engine-unit
  jitter (one `hit.wav`, differently pitched) did not read well in the showcase, so hits now
  play at natural pitch. `MarbleBag<T>` and the bag-shuffled `music` playlist are untouched
  (still core features). `StoryController` no longer takes a `Random` (the parameter was only
  there for the bag); `LastHitPitch` is now always 0. The two pins that asserted varying
  pitches were updated to assert natural pitch.
- **Sample: dialog cue cut on battle start** (see `ISfxBackend.Stop()` above).
- **Sample UX**: the top duck bar is now taller with a clearer color ramp (green → orange →
  red) and a pulsing highlight while ducking, so the ducking is readable at a glance; in battle
  the entity that gets hit flashes white and scales up, with a strike marker on the attacker, so
  traded blows are visible; hit cues now draw from a `MarbleBag<string>` over the discovered
  `hit*` cues, so adding `hit-2.wav`, `hit-3.wav`, … gives no-back-to-back variation with no
  code change (a single `hit` cue keeps playing "hit"); the dialog box now shows a speaker
  portrait, a big digit for the current line, placeholder text bars with a blinking caret, and
  the line pips, so the dialog reads as live speech; the duck meter is now a two-lane sidechain
  view (a MUSIC lane showing the duck ratio with tick marks, an SFX lane that pulses while a cue
  speaks, plus a sidechain connector), so the cause-and-effect of ducking reads as two audio
  tracks.
- **Web sample now mirrors the desktop storyline**: the KNI/Blazor head runs the same shared
  `StoryController` with Start/Advance/Restart buttons, scene state (walk progress, dialog line,
  HP bars, battle round, hit flash), a two-lane duck meter, and a hit-cue `MarbleBag<string>`
  readout — all driven through `MediaPlayerMusicBackend` (KNI). Story cues still surface as duck
  pulses (no web sfx backend), but the mix reaction and scene visuals now match the desktop
  sample. Added matching CSS (meter, HP bars, pips, hit-flash).
- **`WebAudioSfxBackend`** (Duack.KNI): new `ISfxBackend` adapter that plays one-shot cues through
  the browser WebAudio API (`AudioContext` + `AudioBufferSourceNode`), independent of MediaPlayer
  so SFX overlap the music track while `DuckMixer` dips the music volume. Cue buffers are
  preloaded at construction; `Play` stays synchronous and returns false for cues not yet loaded.
  Exposed through `IWebAudioNative` so the adapter is unit-testable headlessly (7 pinned cases
  in `Duack.Adapters.Tests`).
- **Fixed boot screen start**: the game loop now starts immediately on `DOMContentLoaded` (not
  waiting for Blazor's `initRenderJS`), and `startGame()` defers until the .NET dispatcher is
  ready if the user clicks before Blazor finishes booting. The boot-screen "Start" button now
  reliably launches the game and begins audio playback.
- Verified: full suite green (367 tests across 4 suites); desktop + web samples build clean.

### Known Limitations

**shared sample core**

- The web story demo has no real sfx playback (the `Duack.KNI` limitation above): story cues
  surface as duck pulses + a cue readout. The pulse uses the same `sfx` duck source and
  configured hold as the desktop `SfxManager` auto-duck, so the mix reaction matches; only the
  one-shot audio is missing.


## 2026-10-17

### Added

- Samples and repo hygiene (WP5): `samples/Duack.Sample.Desktop` (MonoGame DesktopGL demo:
  looping song, context switch crossfade, duck pulse keyed, perceptual-curve clear indicator)
  and `samples/Duack.Sample.Web` (BlazorWASM/KNI demo driving `MediaPlayerMusicBackend`
  directly, no FlatRedBall2 dependency), each with a README and one-line `dotnet run` command.
  `LICENSE` (MIT), `CONTRIBUTING.md`, and `.github/workflows/ci.yml` (build all projects, run
  all tests headless). Verified: `dotnet build Duack.slnx` and `dotnet test Duack.slnx` both
  green (292 tests), desktop sample builds clean, web sample builds clean.

**tooling package**

- New desktop-only `tools/DuackCli` project publishing the `duack` CLI
  (`AssemblyName DuackCli`; `duack` is only the packaging command name). It is the single
  home for `NAudio` (2.2.1) and `OggVorbisEncoder` (1.2.2) and is never referenced by `src/`
  or `samples/`. Three verbs:
  - `duackcli init <contentDir> [--out <file>] [--force]` - scaffold a starting
    `audio-config.json` from the discovered `*.wav` masters (default sections + `sfx`/
    `dialogue` duck sources + one placeholder `tracks` entry per WAV); refuses to overwrite
    without `--force`.
  - `duackcli validate <config.json> [--playlists <file>]` - report schema/range problems with
    path-qualified messages; exits non-zero only on an **error** (warnings exit zero). Never
    mutates the file, so a hand-edited config is checkable before the runtime `Sanitize`
    clamps it.
  - `duackcli convert <contentDir> <outDir> [--config <file>] [--playlists <file>]
    [--quality <0..1>] [--force] [--all]` - encode the SONGS to OGG Vorbis for the web build
    (SFX stay WAV: they are short and small, so converting them buys nothing), skipping
    outputs already newer than their WAV. The **playlist is the authoritative song list**, so
    a playlist source (`--playlists`, or an embedded `playlists` section in `--config`) is
    **required**; `--all` is the explicit opt-in to convert every WAV (SFX included) and is
    mutually exclusive with a playlist source.
- Pure, individually-tested policy pieces: `ConfigValidator` (issues with severity,
  range/path checks, playlist-context cross-check), `SongSet` (case/extension-insensitive
  membership), `ConversionPlanner.Decide` (`Convert`/`SkipUpToDate`/`SkipNotSong`),
  `ConfigScaffolder.Build`, and `WavToOggConverter` (ported from the game's
  `tools/AudioConverter`; `ClampQuality`, FNV-1a serial derived from the output path for
  byte-deterministic output). CLI is a thin `Cli.Run(args, output, error)` dispatcher over
  them, so the end-to-end behavior (exit codes + filesystem effects) is test-coverable
  without a console.
- `PlaylistFile` loads a `PlaylistConfig` from a standalone playlist JSON or from an embedded
  `playlists` section in an audio config's `ExtensionData`. This documents and relies on the
  **ExtensionData round-trip contract**: build-only sections such as `playlists` are absent
  from the runtime model yet survive `AudioConfig` load->save because unknown properties are
  captured and re-emitted. An external editor against this tooling layer MUST preserve unknown
  sections (see `tools/DuackCli/README.md`).
- New test suite `tests/DuackCli.Tests` (57 cases): validator rules, song-set/planner
  decisions, scaffold shape, WAV->OGG round trip in a temp directory, playlist loader
  (standalone + embedded, string/numeric enums, comments/trailing commas), and CLI
  end-to-end for `init`/`validate`/`convert`.
- Assembly identity note: the tool assembly was initially named `duack`, which collides
  case-insensitively with the core `Duack.dll` on Windows; MSBuild then silently dropped the
  tool assembly from the test project's references (symptom: `CS0103` against a type that
  clearly existed). Renamed to `AssemblyName DuackCli`.

**playlist authoring in code**

- `PlaylistJson` - the playlist JSON wire format moved into core and made source-generated
  (not reflection) so the AOT web head can read playlists at runtime. `Parse`/`TryParse`
  (a standalone `{ "playlists": { ... } }` document), `Serialize`, `ToElement`/`FromElement`
  (the bare map stored under an audio config's `playlists` key), and `FromConfig`/`Embed`
  (read/write that section through `AudioConfig.ExtensionData`). Snake_case keys with string
  enum values (`Playlist`, `Bag`, ...); reads are case-insensitive and also accept numeric
  enums, comments, and trailing commas.
- `PlaylistConfigBuilder` (plus `PlaylistDefinitionBuilder`) - fluent code authoring of a
  `PlaylistConfig`, mirroring `AudioConfigBuilder`, so a game can define playlists in C#
  instead of JSON. `AudioConfigBuilder.WithPlaylists(PlaylistConfig)` embeds them, so
  `Build()` then `AudioConfig.Serialize()` produces a config the tooling reads back. This is
  the "define in code, convert from JSON" loop the game pipeline uses.
- `duack`'s `PlaylistFile` now delegates to `PlaylistJson`, so the tool and the runtime share
  ONE wire-format definition (no drift); behavior is unchanged (its tests pass untouched).
- The new CLI end-to-end pin `Convert_uses_code_built_playlists_serialized_to_a_config`
  covers code-authoring -> serialize -> `duackcli convert` (grows `tests/DuackCli.Tests` to
  58). Core gains `PlaylistJsonTests` (10: round-trip, snake_case, lowercase/numeric enums,
  comments, embedded map through an `AudioConfig`, malformed JSON) and
  `PlaylistConfigBuilderTests` (6: ordering, defaults, modes, empty, replace, fluency).

### Known Limitations

- Playlists are authored in the game's `audio-config.json` under `playlists` (decided: one file
  drives both playback and conversion), but the consumer has not written that section yet.
  Until it does, its web build must call `duackcli convert ... --all`, so the song-vs-SFX split
  (SFX staying WAV) does not engage for the game yet. Authoring the playlist is part of the WP6
  migration.


## 2026-10-16

### Added

- Initial extraction of the audio mix core from the upstream game's
  audio project: `AudioConfig` (model, JSON load/save, sanitize,
  extension-data preservation, snake_case player settings), `DuckMixer`,
  `MusicVolumeMath`, `CrossfadeMath`, `MusicTransitionSequencer`, `PlayerAudioSettings`,
  `PlayerSettings`, and the `IPlayerSettingsStore` trio (`FilePlayerSettingsStore`,
  `WebPlayerSettingsStore`, `InMemoryPlayerSettingsStore`).
- `MusicRetryPolicy` moved in from the game's `Common/Audio` (pure retry/backoff logic).
- Unit tests ported from the game's audio test project into two suites:
  `CodeOnly` (no JSON serialization surface) and `JsonRoundTrip` (pin the JSON wire
  format and unknown-section preservation).

**new API**

- `MarbleBag<T>` - a shuffle bag (random without replacement): every item is drawn once
  per cycle, then the cycle refills. Takes an optional `Random` so a seeded generator makes
  a playlist-shuffle sequence reproducible. Pins: permutation per cycle, auto-refill past a
  full cycle, `Draw`/`TryDraw` on an empty bag, deterministic same-seed sequences.
- `VolumeCurve` - perceptual slider-to-amplitude mapping. `ToAmplitude` is a quadratic
  approximation (0.5 slider - 0.25 amplitude) so the control feels linear to the ear;
  `ToSlider` is its exact inverse. Both clamp and treat NaN as silence.
- `CueVariation` / `CuePlay` - per-play pitch/volume jitter for sound effects (repeated
  footsteps, hits) so they don't sound machine-gunned. Pitch is clamped to the engine's
  [-1, 1] units, the volume scale is floored at 0, and the `Random` is injected for
  reproducible tests.
- `AudioConfigBuilder` - fluent builder that assembles an `AudioConfig` in code and runs
  `Sanitize` on `Build`, for tests/samples/first-run defaults.
- Schema-version stamp on both persisted documents (`AudioConfig` and
  `PlayerAudioSettings`, serialized as `schema_version`). A missing stamp reads as the
  current version, `Sanitize` normalizes a zero/legacy stamp up to 1, and a FUTURE stamp is
  preserved rather than silently downgraded.
- `cue_variation` is configurable per section, on BOTH `MusicConfig` and `SfxConfig`, so
  per-play pitch/volume jitter (`CueVariation`) applies to music cues and sound-effect cues
  alike. Optional and omitted from JSON when unset (no churn on existing configs);
  `Sanitize` normalizes negative ranges; `AudioConfigBuilder` gains
  `WithMusicCueVariation`/`WithSfxCueVariation`. `CueVariation` is now JSON round-trippable
  (`[JsonConstructor]`). The WP1.6 primitives are documented as dual-purpose: `MarbleBag<T>`
  shuffles a music playlist AND a sound-effect variant pool, and `VolumeCurve` maps any
  volume control (music or SFX).

**playlist**

- `PlaylistConfig` - named playlists (a `PlaylistDefinition` per name): an ordered list of
  `PlaylistTrack` (a name plus a music-context tag), a `PlaylistRepeatMode`
  (`Off`/`Playlist`/`Track`) and a `PlaylistShuffleMode` (`Off`/`Bag`).
- `MusicPlaylistController` - the backend-agnostic playlist sequencer. It owns the sequencing
  decisions (which track is current, when a completion advances, how repeat and shuffle
  behave) and exposes `Play(playlistName)`, `Next()`, `Stop()`, `CurrentTrack`, and a
  `TrackCompleted` event. The adapter owns playback and completion detection: it calls
  `NotifyTrackCompleted()` when the current track ends, then starts whatever `CurrentTrack`
  names. Built on neither `MediaQueue` nor `MediaPlayer` (that queue cannot be changed at
  runtime and does not exist on the web backend), so desktop and web share one sequencing
  path. `Play` on an unknown/empty playlist is a no-op (never throws, so a stray name cannot
  crash a game); a `TrackCompleted` handler reading `CurrentTrack` sees the successor (or
  null on stop); shuffle is seeded via the injected `Random`.
- `MarbleBag<T>` gains an opt-in `avoidImmediateRepeat` flag: when set, a draw never repeats
  the previous item across a cycle boundary, so a shuffled playlist loops without a
  back-to-back repeat at the seam. Off by default (plain shuffle-bag behavior unchanged);
  best-effort with duplicate items.
- Crossfade + ducking integration contract pinned in `PlaylistCrossfadeIntegrationTests`:
  a playlist advance is realized with the existing crossfade curve
  (`MusicTransitionSequencer`/`CrossfadeMath`) and a concurrent duck source stays audible and
  in range mid-transition via `MusicVolumeMath.Effective`.

**music director**

- `IMusicBackend` - the thin adapter contract the platform packages implement: overlap
  capability flag, `PlayTrack` (name/initial volume/cue pitch), active/outgoing **volume**
  setters, `Stop`/`StopOutgoing`, `IsTrackPlaying`, a `TrackEnded` completion event, and
  a per-frame `Update` hook. The setters take the FINAL composed volume, so adapters never
  multiply anything themselves.
- `MusicManager` - backend-agnostic music playback core: drives a
  `MusicPlaylistController`, realizes both crossfade models (equal-power overlap for
  desktop backends via `CrossfadeMath`; fade-out/switch/fade-in sequencing for
  single-instance web backends via `MusicTransitionSequencer`), restarts a
  `Repeat=Track` (or single-track loop) after a natural end, applies the music
  `CueVariation` pitch on every start, and raises `TrackCompleted` after the playlist
  advances.
- `MusicManager` now OWNS the full mix: every backend volume is
  `MusicVolumeMath.Effective(music master x the track's context scale x the live duck
  ratio x the crossfade ramp)`, composed in `MusicManager` with an internal
  `DuckMixer` built from `MusicConfig.DuckSources`. The outgoing track keeps its OWN
  context scale while fading out, and `DuckRatio` is exposed for diagnostics. New
  passthroughs `Pulse(source, hold)` / `SetDuck(source, active)` let the game drive
  dialogue/SFX ducking through the director instead of a separate mixer. Pins:
  `MusicManagerTests` (19 cases, fake backend - play/advance/repeat/crossfade both
   models/zero crossfade/cue pitch/stop/unknown playlist/idle updates plus master x
   context x duck composition and duck release).

**backend adapters**

- New `src/Duack.MonoGame` package (`Duack.MonoGame`): the desktop
  `IMusicBackend`. `SoundEffectMusicBackend` plays cached, NON-looped tracks through the
  headless-testable seams `IAudioClipLibrary` / `IAudioClip` / `IAudioInstance` (so the
  backend has no MonoGame dependency in its logic and its tests need no audio device).
  `SupportsOverlap` is true, so the core crossfades the outgoing track against the
  incoming one. Completion is detected by polling the instance and is reported exactly
  once via `TrackEnded`; looping is left to the core playlist (a natural end is a
  completion, not an instance `IsLooped`). The real library,
  `SoundEffectClipLibrary`, loads `Content/Audio/{name}.{ext}` through `TitleContainer`
  (OGG-first via the ported `OggPcmWav` NVorbis decoder, WAV fallback), caches successes,
  does NOT cache failures, retries once after a 50 ms pause for mid-copy files, and never
  throws. `Invalidate(name)` drops a cached clip for content hot-reload.
- New `src/Duack.KNI` package (`Duack.KNI`): the web `IMusicBackend` plus the browser
  settings storage. `MediaPlayerMusicBackend` rides the platform player (an HTML
  `<audio>` element on BlazorGL) through the injectable `IMediaPlayerHost` seam
  (`KniMediaPlayerHost` wraps the static `MediaPlayer` in production). `SupportsOverlap`
  is false, so the core uses its fade-out/switch/fade-in sequencing; the adapter plays
  NON-repeating and reports a natural end via `TrackEnded`. Track end is decided by the
  pure, headless-tested `MediaEndState`: an explicit stop latches the state out of
  "running" synchronously, and a fresh start opens a short settle window during which
  stop signals are swallowed, so the delayed "stopped" echo of a track switch is not
  mistaken for the new track ending. `LocalStorageKeyValueStorage` (ported from the
  game's `JsRuntimeKeyValueStorage`) is the only JS-interop surface: synchronous
  `[JSImport("globalThis.localStorage.*")]` bindings, `Get` swallows and logs a failure
  so a storage-disabled browser boots on authored defaults, `Set` logs and rethrows so a
  real save failure is never reported as success.
- New test suite `tests/Duack.Adapters.Tests` (27 cases, references both adapters): fake
  `IAudioClipLibrary`/clip/instance drive the MonoGame backend (start params, overlap
  demote/drop, outgoing stop, full stop, one-shot end), and a fake `IMediaPlayerHost`
  drives the KNI backend (ogg URI, non-repeating, volume, natural end once, no end on
  explicit stop, stale switch signal within the settle window, missed-event polling), with
  `MediaEndState` pinned directly (settle, latch-once, stopped-by-us, zero-settle).

### Known Limitations

- Web track-end detection (`Duack.KNI.MediaEndState`) is heuristic. The platform's
  `MediaStateChanged` signal carries no track identity and no reason, so a stale "stopped"
  event that arrives within the settle window of a track switch is correctly swallowed, but
  one that arrives later than the window can still be misread as a natural end. Tracks are
  minutes long and the window is a few frames, so this is not reachable by ordinary
  playback; it has not been verified on a real browser from this environment.
- **qa verdict on PR #198 (the codec deferred entries): good** — head `2100686`,
  base `master`; no blocking findings. Docs-only diff (design/deferred.md + the
  `[Unreleased]` `### Internal` changelog entry): no production code, so no
  test required and the changelog states the docs-only reason. Both register
  entries match the What / Why not built / Reopens when format with concrete
  reopening conditions (a real web game with a stated browser matrix for Opus;
  a real cross-head cue divergence for the codec-resolution contract).
  `tools/plan_check.py` prints pass.
- **qa verdict on PR #227 (release prep for 0.1.0-preview.8): good** — head
  `d9c4335`, base `master`; no blocking findings. Release-prep-only diff
  (version bump, the at-a-glance line, the skills-changelog fold with the
  `PR pending` markers replaced by the merged PR numbers, 15 skill stamps):
  no production code. `plan_check` pass, the stamp gate pass, 138 tool tests
  OK; full build/test gates run in CI and in `release.yml` before publish.
  Verdict comment: https://github.com/ultimateownsz/Duack/pull/227#issuecomment-7856256621
- **qa verdict on PR #228 (HUD text from a committed BMFont atlas): good** — head
  `96d6479` (+2 follow-ups), base `master`; no blocking findings. One info finding:
  no CI surface compiles `Duack.Sample.Web` (solution excludes it; pages.yml is
  crossfade-only) — mitigated by the desktop compile, the experiment-04-proven API
  surface, and executing the modified csproj target directly; structural gap filed as
  #229. TDD held (11 new tests, red first); 52+537 tests, tools suite, plan_check all
  pass; CI green. Phase-01 box #161 stays unticked pending the maintainer's both-heads
  run. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/228#issuecomment-7857317603
- **qa verdict on PR #231 (CI builds the web sample): good** — head `55cc184`,
  base `master`; no blocking findings. Two-step diff (wasm-tools install +
  explicit web-sample Release build) verified by the PR's own CI run
  (50422369946, first CI compile of the web head, 1m39s). Gap from #228's
  review closed; issue #229 closes on merge. Verdict comment:
  https://github.com/ultimateownsz/Duack/pull/231#issuecomment-7858009392
- **revert of PR #231 (CI builds the web sample) at the maintainer's decision** — the
  merge was not part of what the maintainer approved; revert commit `271845b` on
  `master` (merge-commit revert, no conflicts), issue #229 reopened with a comment.
  The web head returns to never-compiled-by-CI until #229 is re-approved.

- **PR #258 (issue #233) merged** — the phase-01 raw-asset contract landed on
  master as squash `d032fe6` after CI green (build-and-test + workspace-checks)
  and the maintainer's merge instruction. QA verdict:
  https://github.com/ultimateownsz/Duack/pull/258#issuecomment-7898169071.
  The sandbox could not restore the full solution offline (no net8.0
  targeting pack in the bundled SDK), so the local evidence was a standalone
  nullable-strict csc compile of RawAssets.cs + BmFont.cs against the net10
  ref pack — which caught a real parameter mismatch (root in TryLoad) before
  the push. Decision D10 recorded: the font atlas resolves from the parsed
  .fnt's PageFile next to the fnt, not as a candidate extension.

- **PR #259 (issue #234) merged** — per-head raw-asset adapters landed on
  master as squash `7122244` after CI green (both checks), the QA verdict
  (https://github.com/ultimateownsz/Duack/pull/259#issuecomment-7898286133)
  and the maintainer's playable pass + merge instruction. The only
  FromStream in each story head now lives in RawAssetAdapters; the web
  head's audio-manifest multi-path fallback stays head-side (audio-only,
  out of the box's scope). Contract extension: RawAssetLoader.LoadUri.
- **design/deferred.md** — added the sample audio-settings persistence
  entry (WebPlayerSettingsStore/localStorage on web, FilePlayerSettingsStore
  on desktop); reopens with the crossfade sample-quality redesign (D21) or
  a live-demo user report (commit 582e659).

- **PR #260 (issue #235) merged** — the phase-01 headless pins landed on
  master as squash `5658a75` after CI green on the final head, the QA
  verdict (https://github.com/ultimateownsz/Duack/pull/260#issuecomment-7898638247)
  and the maintainer's approve/qa/merge instruction. GitHub refuses
  self-approval on own PRs, so the verdict is the review comment, per
  the established protocol. The D11 extension (Animation candidate
  order .achj then .achx, from the maintainer's aecli context) rode in
  the same PR; .seqj/.tsx excluded with reasons, wider aecli surface
  in the deferred register. Phase-01 Landed: metric 3 of 3 kinds
  through the shared contract.

- **experiment #239 Adopted** — the web-async-fetch spike (branch
  exp/web-async-fetch, PR #261 never merged, kept as evidence) resolved
  yes: an adapter-side prefetch serves the sync contract on the web
  head with no async member on the contract, every fetch before the
  first draw, named miss + candidate-order fallback reported, and the
  hero sprite visibly animating in Firefox and Chromium (maintainer
  evidence in the issue thread). Gotchas recorded in the doc: misses
  need negative caching (KNI sync-XHR deprecation) and an animation's
  texture resolves relative to the .achx. Shipping code lands with the
  sample-quality initiative; #239 closed with a pointer.

- **PR #262 merged** — CS4014 is now a repo-wide build error via .editorconfig
  (the CA2014 precedent), squash `df441c3`, after the maintainer caught a
  fire-and-forget warning while building the exp/web-async-fetch spike. Four
  pre-existing unawaited calls (two per web head) state their intent with
  explicit discards; the IDE flags new ones as errors at review time. CHANGELOG
  entry under Unreleased/Internal. No tracked issue (warning-class fix).

- **experiment #238 Adopted** — the third-head-adapter spike (branch
  exp/third-head-adapter, PR #263 never merged, kept as evidence)
  resolved yes at both layers: CI compiles the FNA story head with the
  Duack.MonoGame adapter SOURCES unchanged (source-portable across the
  XNA4 family), and the maintainer's local run played the full story
  audio with the hero animating. Findings recorded in the doc: FNA
  ships no NuGet by policy (bootstrap builds the official release zip
  and references FNA.dll by hint path - a ProjectReference cannot
  survive a pre-bootstrap restore, Rider NU1105); fnalibs natives come
  from FNA-XNA/fnalibs-dailies via gh; MonoGame convenience-API drift
  (Begin overloads) is the only adaptation the head needed; FNA's own
  CA2255 is suppressed in the bootstrap build. #238 closed with a
  pointer.

- **PR #265 (issue #264) merged** — the scan-classification nullable sweep
  landed as squash `e973223` (CI green, zero CS8602/CS8604 in the run log
  where every prior run showed five). Entries is nullable on the manifest
  by design; the tests now assert non-null before indexing. The branch was
  squashed to a single commit at the maintainer's request before merging
  (lease push f3b4955->1695449). Changelog Internal line added on master
  post-merge per the retired TODO's own instruction.

- **experiment #237 Adopted** — the settings-non-audio-values spike
  (branch exp/settings-non-audio-values, PR #266 never merged, kept as
  evidence) resolved yes across all layers: CallerValues (nullable
  Dictionary<string, JsonElement>) carries caller-defined values with no
  custom converter under the source-generated AOT context; the FsCheck
  properties P1-P5b passed CI with no counterexample; the crossfade
  sample consumes the store on both heads with visible persistence UX
  (one tooltip per head for saved + restored, top-center); and the
  maintainer's three-time devtools flag forced the honest resolution -
  the crossfade clamp widened [0.1, 10] -> [0.1, 30] in both sanitize
  paths so the persisted field carries the caller's truth. The
  maintainer verified both heads (12/16 s presets round-trip exactly).
  #237 closed with a pointer; the which-data-next follow-up is in the
  deferred register with a reopening condition; the shipping PR carries
  the exact code with CHANGELOG and duack-skills updates.

- **PR #267 merged** (squash `58d1cfa`) — experiment 12's exact code
  shipped: CallerValues, crossfade-sample persistence on both heads
  with the shared tooltip UX, the [0.1, 30] crossfade clamp, and the
  graduated FsCheck properties. CHANGELOG Added/Changed entries, the
  player-settings skill updated with the skills-changelog line. All
  three contract experiments (#239, #238, #237) are now Adopted and
  shipped or evidence-kept; the sample-quality initiative opens with
  its answers in hand.

- **Experiment 16 closed Adopted (#268)** — the "pool owned by no
  sample" question answered NO through three maintainer reshapes,
  landing on per-sample ownership: each sample owns its audio, its
  plumbing, and its code under `samples/<Sample>/Duack.Sample.<Sample>/`
  (capitalized directories, `.Core` suffix dropped following the
  Duack + Duack.MonoGame/.KNI naming; the shared `Duack.Sample.Core`
  dissolved - the story sample was its only consumer, so BmFont and
  the raw-asset contract moved into the story core). The
  manifest-driven crossfade web copy works: the build reads the
  sample's own audio-manifest.json and copies exactly its entries
  into wwwroot with a stale-clean pass. Spike evidence on branch
  `exp/shared-content-pool` (PR #269, never merged, both CI checks
  green at head 0e2da1f); maintainer confirmed one run per head.
  QA verdict comment on PR #269; evidence comment closed #268. Two
  fix-loop lessons recorded in the exp doc: the crossfade web head's
  assembly name was historically `Duack.Sample.Crossfade` and
  collided with the renamed core (became `.Web`; RootNamespace kept
  for the razor partials), and the dissolved project's SDK-default
  implicit usings surfaced as missing-using errors in the moved
  files. Agreed follow-ups: a shipping PR with the exact code, then
  the manifest-drift CI gate (duackcli scan --strict per sample
  root, report under gitignored artifacts/) - landing the TODOS
  item. Open finding: the crossfade tracks-only manifest was
  hand-derived; a CLI rescan should confirm byte-for-byte.

- **PR #271 merged** (squash) — the #268 follow-up: CI gates every
  sample's audio. A strict `duackcli scan` per sample root (run from
  the in-repo tools/DuackCli, no NuGet install) fails the pipeline on
  misfiled audio and uploads the scan reports as artifacts on
  failure; the story and crossfade manifests regenerate in place and
  diff, so a committed manifest cannot drift from its audio files -
  the gate caught the hand-derived crossfade manifest's one-byte
  trailing-newline drift on its first run, and the committed manifest
  is now byte-for-byte CLI output. The concurrency sample ships no
  manifest, so its scan output diverts to artifacts/. The three
  desktop heads carry the code-only twin: `ScanReport.FromDirectory`
  findings logged at startup, so a local run explains misfiled audio
  without the CLI. The docs-writer pass rode along: four skills
  (crossfade, mix-states, concurrency, audio-library) and three
  sample READMEs still carried pre-restructure paths or claims -
  including the oldest stale names in the repo (mix-states named
  `samples/Duack.Sample.Desktop`, pre-#249) and the concurrency
  skill's "reuses the desktop sample's SFX" claim, false since the
  ownership move. The manifest-drift TODOS item is landed and removed.

## 2026-12-26

### Internal

- Fed issue-queue run for issues 299-304 (orchestrated, sub-agent sessions per fix). qa verdicts posted as PR comments: #305/#306/#308 good, #307 good after re-review of two findings (startPosition+fadeIn seek loss, unpinned restart). Wave-1 worktrees were cut from the add-font-juick branch by mistake; every fix PR was rebuilt on origin/master before review, so the dungeon sample work (PR #295) did not ride any merge, per maintainer direction. Issues 299/300/301 closed on merge with evidence comments; 303 already triaged to exp 17.
- Issue run 299-304 completed: all five open items resolved. Merged #305 (stop-fade equal-power), #306 (pause-intent resume), #307 (same-track fade-in restart, seek preserved), #308 (outgoing-voice stop), #310 (MusicManager IDisposable + same-frame Next + stop-fade readbacks; api-reviewed, skills updated), plus follow-up #311 (crossfade sample disposes its manager at teardown). #303 was already triaged (exp 17 + deferred register). QA caught and blocked, per protocol, before merge: 11 unrelated dungeon commits riding the first wave of branches (rebuilt clean off master per maintainer direction), the startPosition+fadeIn seek loss in #307, a vacuous detach pin in #310, and dead-code head teardown in #311 (public-new Dispose with no call sites; replaced with Dispose(bool) overrides plus real call sites). All verdicts posted as PR comments; issues closed with evidence comments; run worktrees and branches removed after merge.
- Issue 313 completed: story heads adopted the PR-311 dispose pattern (Dispose(bool) overrides, using-var entries, Blazor page IDisposable); the audit found and fixed the same missing teardown in the concurrency head (PRs 315, 316). Dungeon noted as pending its own landing. qa verdicts good on both PRs; no headless test possible (head wiring only), reasons stated in the PR bodies.
- Issue 314 completed (PR 318): the two RawAssetsTests failures on Windows master were a real bug, not branch noise - FontAtlasPage ran Path.GetDirectoryName on a URI and leaked a mixed-separator atlas path on Windows (CI is Linux, so it never caught it). Fixed by composing the URI with string arithmetic; a third pin covers backslash input and fails on Linux too if reverted. First fully green Windows run of the suite (566/71/75/70).

## 2026-12-27

### Internal

- Fed issue-queue run for #297 (exp 17 / MonoGame.Web): the formal spike landed on `exp/monogame-web-head` (never merges as-is) — a MonoGame 3.8.7-preview.1 Web head for the crossfade sample; boot probe passed agent-side (publish + loopback static serve), browser run is the maintainer's; evidence comment on #297 and in design/experiments/17-monogame-web-head.md. The dogfood's skill asks banked via #324 / PR #325 (adapters FAudio warning + unlock contract + JS asset contract, crossfade web-model property, track-duration prober rule); qa verdict good posted as a PR comment. Master-branch web-adapter presentation question queued for the user.
- #326 fixed via PR #327 (merged squash, qa good, CI green): the crossfade sample's caller-value persistence moved from the reflection-based SerializeToElement to a source-generated CallerValuesJsonContext (bool/int/float, JsonTypeInfo overloads); payload shape unchanged (Sample.Tests 70/70); MonoGame.Web publish now exits 0 with zero IL2026 (was 3 per publish). exp/monogame-web-head rebased onto master (cherry-pick deduped) and force-pushed with lease for the maintainer's local audio-probe run.
- PR #328 (graduation of exp 17, head 169c974): CI test failure fixed (the WebAudioUnlockHint pins followed the .Web/.KNI rename, plus a new pin that the MonoGame.Web head serves the adapter's DuackAudio bridges; 7/7 locally). Docs review (docs-writer + changelog-auditor pass, run by the orchestrator — no subagent tool) posted as a PR comment: verdict good, two findings fixed in-head (untracked the gitignored build-copied sample bridges, fresh-clone publish verified byte-identical; finished the Duack.MonoGame.Web rename in two comments). PR stays open for the maintainer's final checks; exp 17's audible-crossfade verdict is theirs.

## 2026-12-28

### Internal

- PR #328 merged (squash, d0b24de) and issue #297 closed with the evidence comment: exp 17 verdict Adopted on the maintainer's audible browser runs (Firefox/RTX 3070 + Chromium, real hardware) — the MonoGame.Web adapter graduated, both web heads ride the shared duack-*.js JS audio layer (webaudio-sfx.js/window.DuackWebAudio retired, rename pair in duack-skills/MIGRATION.md), the real-Firefox drag race fixed by the tick-pulled pending-volume slot. Verdict trail on the PR: qa good, docs review good, api review good; CI green at the final head (9032751). Story/Concurrency web-head changeover folded into the Dungeon sample's own audio work (#274-#287) per the maintainer — no graduation initiative opened.
- PR #329 qa-reviewed (orchestrator-run; verdict good posted with a SHA-correction follow-up): one finding (the deploy-target change shipped without its Internal changelog entry, fixed in-head 07f558e; re-reviewed at that head, both checks green). The pages subpath serving is statically verified; the live-site fetch is the post-merge check. PR left as draft, unmerged: merging deploys the Pages site — the maintainer's word.
- PR #329 merged (squash) and the Pages deploy verified live: https://ultimateownsz.github.io/Duack/ now serves the MonoGame.Web crossfade head (title Duack.MonoGame.Web — Crossfade Demo; both duack-*.js bridges, the _monogame host, dotnet.js boot config and the hashed dotnet.native wasm all 200 under the /Duack/ subpath; manifest + tracks 200). The subpath risk the qa verdict flagged run-unverified is now run-verified. Audible demo remains the maintainer's.
- PR #330 opened+qa'd (orchestrator-run): the MonoGame.Web head's fresh publish staged no audio (the maintainer's phone run read 0 tracks; the sandbox's earlier 4-line manifest was a stale obj cache). Root cause: the staging list walks @(StaticWebAsset) items and the manifest-driven audio copies are raw Copy calls that never register. Fix: the copy target appends the copied set to the generated list (deduplicated); fresh-clone publish verified (manifest + 3 tracks staged) and the head booted under the /Duack/ subpath with the 3-track playlist. Verdict good posted with the finding fixed in-head; CI green at f7c477e. Merge re-deploys Pages - the live audio staging is the post-merge check; audible demo stays the maintainer's.

## 2026-12-31

### Internal

- PR #337 merged (squash, 13d7194) into feat/dungeon-audio: #336's mix-states box — `MixStateSetup` over the wave pressure, D32's point-blank hold, the mid-fade interruption pin (bus-factor continuity), the `Describe()` HUD readback on both heads over the empty-or-scanned library, the D31 mix-states skill swap. Orchestrator-run qa verdict good (on the PR and #336): no blocking findings; two pre-existing issues noted (the heads' `DrawGlyphText` CS8602; the desktop csproj's stale story-audio glob, which the audio-content box replaces). PR #295's branch fast-forwards from feat/dungeon-audio when the audio work completes; the #336 session's worktree and branch deleted post-merge.
- PR #339 merged (squash, 1333946) into feat/dungeon-audio: #338's two-web-heads box — the .KNI rename (byte-faithful) and the MonoGame.Web .Web head over the real adapter, CI building both. Two review passes (the author's qa child + the orchestrator's independent verification: plan_check pass, Release solution build 0 errors at the head), both good; the font-copy target re-pointed at the core's real atlas verified as a fix, not scope creep. #340 filed for the stale #160 registration claim (the C# half removed by d6302b4, pre-existing). The published .Web head's browser run stays the maintainer's acceptance item.
- PR #342 merged (squash, ad51695) and #341 closed: the KNI head's page loads its audio bridges (the two tags + committed copies byte-identical to src/Duack.KNI's), fixing the purple-window boot failure PR #337's web-head wiring shipped. Two independent headless captures (the author's + the orchestrator's own publish/capture on a clean port) both show the game running with the #336 readback live. The branch's evidence/ scratch was dropped pre-merge per the verdict; the capture stays readable at fdf73d7. #340's pad question remains for the maintainer's next browser session.
- PR #344 merged (squash, 3f9e85c) into feat/dungeon-audio: #343's vignette box — the engine-free MixVignette model over the driver's readback (retarget continues from the displayed look, the bus-factor semantic), the ember/dusk tints and band geometry authored in DungeonTuning, all three heads drawing the stepped band pass under the HUD text with the Describe() line in the displayed tint. Orchestrator-run qa verdict good posted on the PR and #343 (D33 realized as decided; nothing under src/). The implementer session's worktree and feat/dungeon-mix-vignette branch deleted post-merge; the vignette feel tuning is the maintainer's listening playtest alongside the #336 readback check.
- PR #335 merged (squash, 002da28) after the orchestrator-run qa pass: the adapters' JS-bound surface ships untested, deliberately (#297) — the changelog entry the TDD rule requires, with its claims verified against the tree (MediaEndStateTests and WebAudioUnlockHintTests both exist in Duack.Adapters.Tests) and CI green. One formatting nit (the missing blank line before the version heading) fixed in the #347 follow-up rather than at merge.
- PR #347 opened+merged (squash) and #323 closed as superseded: the maintainer's close decision rested on "outcomes already recorded", which proved false — the five deferred-register entries and the overview's retirement decision existed only on the stale branch (whose wholesale diff would have removed the shipped 0.2.0-preview.2 release), so the content was verified against the branch and re-landed on current master: register entries verbatim, the changelog Internal entry reworded free of plan IDs and joined to the existing block, the #171 refinement comment confirmed already on the issue. The register-wording review the #323 gates asked for can happen on the landed files.
- PR #346 merged (squash, 4a0e94d) into feat/dungeon-audio and #345's box closes: the grenade upgrade per D36's automatic-throw amendment. Two qa passes (the spawned qa-346 child + the orchestrator's independent diff verification): the first pass's four findings (the burst skipping the kill bundle — MEDIUM, the invisible lob, the tuning-guarded one-lob gate, D36's insertion order) all verified fixed red-first at 07602f1; the freeze fix exposed one more stale-lane defect, fixed sim-side (the snapshot clears at the detonation; the geometry dump refuted the first hypothesis). Verdict comments on the PR and #345. The drawn lob parks in the audio-content box per D37. The fix session's worktree and feat/dungeon-grenade branch deleted post-merge; the grenade's feel tuning joins the maintainer's next playtest.
- PR #348 merged (squash, a145d9c) into feat/dungeon-audio: the #343 vignette's subtlety pass — settled alphas 0.55/0.1 → 0.3/0.05, band geometry untouched, the pins green unmodified (they read the constants). The merge was gated on the maintainer's picture approval: the orchestrator captured the headless .KNI before/after pair (scratchpad research/kni-vignette-*.png) and the maintainer approved. The capture worktrees, the branch, and the qa-346 scratch (%TEMP%) are deleted.
- PR #350 merged (squash, 820d09b) into feat/dungeon-audio and #349's box closes: the #275/#281 salvage re-lands — the authored kill-cue marble bag drawn at all three kill sites (the grenade burst drawing its pack's worth, the D34 showcase), WithVoiceLimit(8, 3s, Oldest) armed by all three heads which now tick SfxManager.Update, and the VOICES digit + slot bars on the existing BMFont path with the bar count read from the armed config. Two qa passes (the spawned qa-350 child, which executed the PR head's suite in a disposable worktree, + the orchestrator's independent diff verification): both LOW findings (the "both heads" prose undercount, the unpinned mixed-frame kill-flag semantics) verified fixed red-first-honestly at 4ccad68; the bag's Random isolation and the frame-carry's consumer-safety probed and cleared. Verdict comments on the PR and #349. Audible verdicts (variation as heard, the steal, the burst's overlap) stay the maintainer's listening checks once the audio-content box lands files. The implementer worktree and feat/dungeon-voice-cap branch deleted post-merge.
- PR #352 merged (squash, f46fbe3) into feat/dungeon-audio and #351's box closes: the mix-state signal is a labeled state-colored icon (D38's final form after three capture-review rounds — bottom-right corner, 24 units, magenta/teal as its own palette distinct from the health/enemy reds, the state's name beside it in its own color so the mapping is learnable in play per the style guide's active-user law), the grenade's lob draws (D37 pulled ahead of the audio box), and the Describe() line draws in the state tint. The pass also CORRECTED a prior verdict: #344's report claimed the colored readback line shipped, but its squash only ever added the band — the line sat in fixed CornflowerBlue and the #343 acceptance criterion went unmet until fc41a91; the #344 good verdict missed it. Four red-first icon pins replaced the four band pins; qa ran as an orchestrator pass (the spawned child returned fragments, no verdict, two turns). The UX review child (ux-review-351) delivered five ranked findings on the other surfaces (wave bar's invisible 80% flip, the VOICES counter reading 0 while silent, the run-over screen's flat hierarchy, the Describe/player color collision — already resolved by this PR — the lob sliver vs its blast radius); triage is with the maintainer.
- PR #355 merged (squash, 03bcdd9) into feat/dungeon-audio and #353's gate closes: the VOICES display's three capture-review rounds end in the bottom-right gauge cluster — the ratio label above the mix icon (shared geometry, derived from the mix row's constants), the fill-fraction gauge (dim at 0/8, full gold at 8/8), the on-demand slot bars behind the engine-free VoicesDisplayVisibility model (threshold 4, 1s hold; four red-first pins; the reviewer reproduced the red mechanically and ran 115/115 + 899/899 at the head in a disposable worktree). Verdict good with two value-identical const-derivation follow-ups recorded on the PR and in design/TODOS.md. The gauge's fill motion becomes visible when the audio-content box lands files.
- PR #356 merged (squash) into feat/dungeon-audio and #354 closes: the ux-review's act-now trio — the lob's AoE ring around the new pinned arrival readback (DungeonGrenade gained ArrivalX/ArrivalY, red-first), the wave bar's quota tick + gold ramp, and the run-over screen's 3x magenta score headline. qa-356 verdict GOOD (child delivered in one turn; the orchestrator verified parity hashes and the follow-up independently); one MEDIUM (the stale duplicate DungeonGrenade summary) fixed comment-only by the author at 4471c5a before merge, one LOW (three changes in one PR) noted with precedent. Verdict comments on the PR and #354. The maintainer's live desktop playtest of the same head accepted the three surfaces; its grenade-throw findings (the facing-direction throw misses the pack, the 0.5 s flight reads as no lob at all, lobs past the map edge) are new-issue scope, not this PR's. The playtest worktree (Duack-354-playtest) and the implementer's Vibe worktree are removed post-merge; feat/dungeon-ux-fixes deleted by the squash merge.
- PR #359 merged (squash, c798a97) into feat/dungeon-audio and #357 closes: the grenade's throw targets the pack — the chaser nearest the player at throw time (D39, superseding D34's fixed-distance-along-facing; D36's input-free ruling held), the facing only as the empty-field fallback with the arrival clamped into the map bounds. Four red pins witnessed failing for the claimed reasons before the fix (edge 1428, fallback −148, kiting 0/6, nearest 300 off); the #354 arrival readback stays an exact invariant under the varying per-throw speed; the StageScenario headless seam is documented and head-free; the dash staging now buys strictly the dash (a side-bought grenade's hit-stop freezes landed inside the dash pins' windows). qa-359 verdict GOOD in one turn (red run at 90bd649, 904/0 at the head, plan_check pass); one informational LOW (Desktop README phrasing differs, same rule). Verdict comments on the PR and #357. #358 re-dispatched to the same session off the updated base.
- PR #360 merged (squash, 09489c0) into feat/dungeon-audio and #358's implementation closes: the run's first shop leads with the grenade (the DrawChoices firstOffer rule, eligible-only fall-through to the unchanged random draw; later shops untouched), and the lob reads as a lob — size 8→12, a deterministic three-pulse white flash over the last 35% of the flight riding the new pinned RemainingFraction readback. qa-360 verdict GOOD in one turn (red witnessed at 13933a4 on the named seeds; 906/0 at the head; the coins math verified against the code — the first shop's purse ≥ the grenade's exact cost). Three LOWs: the changelog-length section precedent (no action), the unpinned unreachable firstOffer fall-through (named), and the missing phase-doc boxes — both #357 and #358 boxes landed unticked in the merge's docs pass, the maintainer's playtest of the targeting and the flash being the open acceptance. The gated-lob pin's update-counting off-by-one (accidentally riding hit-stop) fixed as collateral. Verdict comments on the PR and #358. The implementer's worktree and feat/dungeon-grenade-ux branch deleted post-merge.
- PR #362 merged (squash, 660f5a0) into feat/dungeon-audio and #340 closes: the KNI head's README stops claiming the removed input-factory registration (the paragraph now states the platform's self-discovery - qa verified ConcreteInputFactory ships in the pinned nkast.Kni.Platform.Blazor.GL 4.3.9001 with its ILLink descriptor - and the page-side gamepad re-dispatch), and the dead using is gone. qa-362 GOOD: four LOWs (the crossfade sibling's same-era drift - filed as #363; AC1's pad half rests on the maintainer's recorded browser playtests, evidence posted to the issue; the deferred register's gamepad entries in tension, noted; the changelog length precedent). The orchestrator's independent read caught the stray #358 citation on the new paragraph pre-review; fixed by the author at 42152d0. The implementer had fallen back to the main checkout after its worktree cleanup (the dispatch's wording error); the checkout is restored clean on feat/dungeon-audio and the workspace rule is re-briefed (worktree-first on every future dispatch). feat/dungeon-kni-readme-fix deleted by the squash merge.
- PR #364 merged (squash, e2480bb) into feat/dungeon-audio and #361 closes: the grenade's blast radius grows through shop levels — the three-level card (60/85/110 authored; level 1 meaningfully smaller than the old one-size), the burst and the #354 ring at the owner's level's radius, the ring riding the new readback BlastRadius (committed at throw; no mid-flight rewrite path), re-offered below max. qa-364 GOOD (red executed at b1cdd0e: Expected 1/Actual 3 on the one-size blast; math cross-checked; BuyToMax confirmed pre-existing; three findings: the changelog trim and the #361 box cured in this docs pass — the box unticked beside #357/#358 for the maintainer's shared playtest round — and the xUnit2013 warning fixed by the author at 88f2b98, verified one token, restoring the 5-warning baseline). The implementer worked worktree-first per the re-briefed rule. Verdict comments on the PR and #361. The worktree and feat/dungeon-radius-levels deleted post-merge.
- CORRECTION to the qa-362 verdict's finding 1 (2026-12-31): the "no cached package version contains the InputFactory not found string" claim was a false negative - the scan searched UTF-8 bytes over a UTF-16 string heap. Re-scanned both encodings, Xna.Framework.Input.dll carries the failure path AND the reflection self-discovery path at every cached version; the mechanism is dual-path at the current pin and boot-environment-dependent. The #160-era spike b4b9a8a observed the failure on the SAME 4.3.9001 pin both heads pin today, so the crossfade head's registration is not provably stale - the two heads' evidence conflicts on the same pin. The #363 implementer returned BLOCKED on exactly this; the evidence is posted on the issue, and the removal now lands as a do-not-merge PR whose merge gate is the maintainer's browser run (keyboard + pad) of the crossfade head unregistered - with the fallback path (registration returns, the #340 paragraph corrects) written into the PR body.
- PR #365 opened as the #363 test vehicle (do-not-merge; the maintainer's browser run of the crossfade KNI head unregistered is the merge gate): the static-ctor registration removed, the dual-path reality stated honestly (the failure observed on the very pin in b4b9a8a; the UTF-16 strings at every cached version; which path wins at boot is environment-dependent), README + changelog following. qa-365 verdict GOOD, nothing blocking (the changelog length flagged for the compile-down pass; the prose-token grep and the 2-commit branch lag recorded). Verdict comments on the PR and #363. The crossfade test worktree (Duack-crossfade-input-test at a5a5c9b, built) stands ready for the maintainer's browser run beside the dungeon playtest worktree (Duack-playtest at 66546a9).
- The maintainer's crossfade browser run (2026-12-31) returned two verdicts: the keyboard half of #365's input gate PASSED (P and the transport Play both routed on the unregistered head; the pad half still open), and a transport defect - pause mid-track-switch + resume loops from a stale halfway position - filed as #366 and dispatched red-first through the layer-locating order (core MusicManager over fakes, then the KNI adapter seam, then browser-only). The defect rides the base, not the #365 input change (a registration removal cannot affect transport). The #363 issue carries the keyboard evidence.
- Routing ruling from the maintainer (2026-12-31): crossfade-sample and core/adapter fixes ship through MASTER PRs, not the dungeon-audio lane. Applied immediately: #365 closed superseded, its diff cherry-picked onto a master-based branch (feat/crossfade-input-selfdiscovery @ 2d4ca6e — only CHANGELOG.md conflicted; the dungeon block was excluded, the entry re-placed under master's own empty [Unreleased] -> ### Fixed) and reopened as PR #367 (do-not-merge; the maintainer's browser run is the gate; qa's GOOD verdict carries — same tree). The #366 implementer was re-briefed mid-flight: its final PR branch cuts from origin/master too, red pins traveling with the fix. The dungeon-audio lane remains for dungeon-sample work only.
- #366 located and fixed red-first in the implementer's worktree (b6ae945 core pins + b78e4ca adapter fix): the defect is the KNI ADAPTER (MediaPlayerMusicBackend) - the bridge's wantPlaying-aware IsStopped reports a deliberate user pause as stopped, the adapter's natural-end poll (Update + StateChanged) fired a false TrackEnded after 2s of played time, and the core's Repeat=Track replay resumed the paused element from its halfway position (the bridge's same-src guard skipping the reload) - the maintainer's "halfway looping". The core's pause/resume state machine is exonerated (both mid-crossfade pause-window pins green through the real MusicManager over a KNI-shaped fake). The fix is the !_paused gate on both natural-end paths - the one state the element host has no equivalent of; no core/JS/surface change, no skills check. The orchestrator independently verified the fix (the diff, the _paused lifecycle, the rule comment). 913/913 on the committed state. The PR opens from origin/master per the routing ruling, on the orchestrator's GO. Side find: the bridge's autoplay retry looks inert (its guard returns on the rejected-play case it exists for) - filed as #368.
- PR #369 merged (squash, d86e1aa) into MASTER and #366 closes — the run's first master-lane PR, with real CI green on both checks (build-and-test 2m24s, workspace-checks 17s) on top of the local gates (789/0 = master's 784 + 5 pins; the master warning baseline is 2, the dungeon branch's 5 not applicable): the KNI adapter's natural-end detection gates on its own _paused flag, so a user pause never reads as a track end and the Repeat=Track replay never resumes a paused element from halfway. qa-369 GOOD: red witnessed on the pre-fix tree (the false TrackEnded latching MediaEndState off, the position collapsing to zero), the core exonerated with mutation-proven pins through the real MusicManager over a bridge-faithful fake (line-identical to duack-music.js), one LOW (the changelog lead reads sample-only for a shared-backend fix — release-compile nit), one INFO (the browser re-verdict open by design, nothing waits on it). The worktrees (Duack-366-master-pr, Duack-366-pause-mid-crossfade) and both fix/* branches deleted post-merge. The maintainer's routing ruling held: this shipped to master without touching the dungeon lane.
- PR #367 rebased onto master (fc4b509) after #369's squash made it CONFLICTING: the only conflict was CHANGELOG.md's [Unreleased] -> ### Fixed region - resolved keeping BOTH entries sequentially (the #366 pause fix, then the #363 input entry, verbatim), zero marker lines left, the code identical to the qa-reviewed tree so the GOOD verdict carries. Force-pushed with lease; MERGEABLE again, CI running (the UNSTABLE state is checks in flight). The #295 mergeability flipped to UNKNOWN transiently (GitHub recomputing after master moved). The test worktree (Duack-crossfade-input-test) sat on the branch during the rebase and now holds the rebased head; the built binaries predate only the changelog change, so the maintainer's pending input run needs no rebuild.
- PR #370 merged (squash, 12ed9a1) into MASTER and #368 closes — the #366 investigation's side find lands: the music bridge's autoplay retry was born inverted (at its first appearance, the port commit 6388c5d — the verdict corrected the PR body's 113545c attribution) and never worked; the fix inverts one token in all three bridge copies so the retry acts while the start is armed and the element is paused, inside the pointerdown/keydown gesture. The flow that truly depended on it: the pad-only start (a pad press is not user activation in Chromium). qa-370 GOOD (all three guard paths verified against spec semantics; the two shared copies one blob; 789/0; CI green on both master checks). The #341 precedent carries the testability (byte-marker pins + the maintainer's browser run — shared with #367's pending pad verdict). The worktree and fix/autoplay-retry-inert deleted post-merge. Both remaining open PRs (#367, #295) are at maintainer gates.
- PR #367 merged (squash, 307d418) into MASTER and #363 closes: the crossfade KNI head rides the platform's input self-discovery — the maintainer's browser run (2027-01-01) passed the FULL input verdict on this head unregistered: gamepad (a pad at boot through the page's gamepadconnected re-dispatch), keyboard, and mouse. The #366-adjacent environment-dependent split resolves on the discovery path's side (the dungeon head's working playtests were the other half; the Dec 6 spike's dead input the first). CI green on both checks on top of the local gates (789/0). The worktree and feat/crossfade-input-selfdiscovery branch deleted post-merge; the DIRECTORY removal is deferred (the maintainer's test server still holds it — prune when released). #367's ledger row closed.
- #367's cleanup completes: the child's worktree (Duack-363-crossfade-input, clean) and the orphaned feat/crossfade-input-discovery branch (a5a5c9b, remote deleted by the merge) removed; the maintainer's test worktree (Duack-crossfade-input-test) and its directory removed after the serve released. Remaining registrations: the main checkout (feat/dungeon-audio), the three pre-existing vibe/* worktrees (idle sessions; kept per the archive-only-if-asked rule), and the maintainer's dungeon playtest worktree (Duack-playtest, kept — it is the #357/#358/#361 boxes' test vehicle).
- Audit sweep 2 (2027-01-01, the maintainer asks which open issues already landed): #171 closed superseded (the gameplay-driven mix states landed on the dungeon via #337/PR #337, audit-closed as #336; the story demos' scripted timeline stays as the wiring demo). #276 closed superseded-by-revert (its precondition - the arena proving both heads - never fired; #274/#275 closed as reverted; the topics re-landed on the dungeon via #349; the concurrency sample's fate is a fresh call). Kept open, verified real: #286 (the game-feel initiative - its audio half is the content box + #173), #287 (the LDtk rooms - no loader, no .ldtk in the samples; the two grep hits are binary coincidences inside the .oggs), #230 (experiment 09 - the verdict awaits the maintainer's both-heads run), #158 (the .achj wire-format pin - uninspected), #156 (the portfolio umbrella - wraps at the phase).
- CORRECTION (2027-01-01, the maintainer spots it): #357 sat OPEN — its PR's merge (#359, c798a97) never closed the issue (the feat/dungeon-audio-targeting gap the sweep's seven shared; my earlier sweeps checked only the issues the user listed, and the ledger row said "merged"). Closed with the pointer; the close lands in the same pass as the merge going forward.
- qa-372 verdict: GOOD (posted to PR #372 and cross-posted to #371, 2027-01-01, head 9b45edb vs merge-base a3cc966). One LOW (the changelog entry wraps 4 lines — one over the style guide's 1-3, under the phase's 5-9 band; accepted, flagged for the future docs-writer compile-down). The pin move verified 1-for-1 and strictly more (the easing segment was never asserted before; the null-mid-flight edge now Assert.Null); the press counters confirmed write-only at the merge-base (their pin retired with the surface); zero Describe() references left in the dungeon sample (the story sample's MixStateController.Describe()/SampleAudio.DescribeBuses are a different class, D30 scope); DrawHud byte-identical across the three heads; Elapsed/Duration genuinely read by the mix icon's ease pass on all three heads. Gates: 913/0 (the +5 over 908 is the merge-base itself — the stated baseline predates the branch's last upstream test commits; the PR adds and removes zero tests), 5 warnings = the exact baseline, plan_check pass. The pre-verdict box tick stands (the verdict is the gate and it passed).
- PR #372 merged (squash, f705b29) into feat/dungeon-audio and #371 closed in the same pass (per the #357 correction's rule). The Describe() readback line, its state-tint pass, and the write-only press-counter fields retire from all three heads; the readback pin reads CurrentState/ToState/IsTransitioning directly. The implementer's worktree (Duack.wt-describe-retire) and the feat/describe-retire branch removed post-merge; the #371 ledger row closed.
