# Duack vNext — PR review record

Durable record of review verdicts that affected this plan workspace. Each entry is a snapshot of
the PR head at review time, so findings stay re-derivable after the branch moves. Produced by the
`/pr-review <number>` workflow (`.opencode/commands/pr-review.md`).

## PR #22 — chore: add plan splitter and per-slice vNext workspace

- Reviewed: 2026-11-22
- Head at review: `c09b05414ac51f3d25185139af56e4ccdbee6646`
- Base: `master`
- Verdict: **blocked**
- Reviewer: `qa` subagent; blocking findings independently verified against the live PR head

### Blocking

**F1 — Changelog entry missing from the PR head.**
- Rule: `AGENTS.md:8-12` — every code change needs a dated, categorised entry under `## Unreleased`
  with a PR/issue reference before it lands.
- Proof: `gh pr diff 22 --name-only` at head `c09b054` lists 15 files and no `CHANGELOG.md`. That
  file has `#### 2026-11-22` (the PR #23 agent-crew entry) but no `2026-11-20`, no `plan_split`, no
  "plan splitter", though the PR body claims a dated 2026-11-20 entry under `### Added`. The old
  local tip `0838e14` did contain it; the merge commit that is the real PR head dropped it in
  conflict resolution. Even that version lacked `(#22)`.
- Required: restore under `Unreleased → Added → #### <date>` with `(#22)`.
- Status: fixed in the follow-up commit on this branch that adds this record.

### High

**F2 — Slice A state describes landed code that is absent from this base.**
- Rule: `AGENTS.md:84-85,134-139` (durable, walk-testable state); `CONTRIBUTING.md:44`.
- Proof: `voice-concurrency/STATUS.md:5` and `:7-9` say the core, tests, skill, sample and 392 green
  tests "landed" and call `feat/voice-concurrency` "not pushed"; `README.md:14` repeats it. At the
  PR head there is no `samples/Duack.Sample.Concurrency/`, no `duack-skills/concurrency/SKILL.md`,
  no `VoiceLimits`/`PlayDetailed`/`ActiveVoiceCount`, and `SfxManager` has no `Update`. The branch
  *is* on the remote (`29aa0c6b…`).
- Required: record Slice A as unmerged work on this base, or move the state docs to the branch that
  carries the code.
- Status: open.

### Medium

**F3 — Contradictory slice-folder convention.**
- Proof: `SHARED.md:101` says unstarted slices keep a spec-only folder; `README.md:6-8` and
  `plan/01-vnext/overview.md:12-13` say the folder is created only when the slice starts; the PR
  ships folders for B–E.
- Required: pick one rule and align all three files.
- Status: open.

**F4 — Index advertises a phase with no phase doc; `plan_check` does not cover `docs/`.**
- Proof: `plan/plan.md:55` has `| Duack vNext | 01 | plan/01-vnext/overview.md | In progress |`, but
  `plan/01-vnext/` has no `phase-01-*.md`. `tools/plan_check.py:24-27` excludes `docs/` and
  `:114-125` only validates phase docs that exist, so its `pass` says nothing about this layout.
- Required: add the phase doc or change the index row; extend the checker to cover the new docs.
- Status: open.

### Low

**F5 — Broken antecedent in AGENTS.md.**
- Proof: `AGENTS.md:141` says "split it into the per-slice shape above", but the shape is defined in
  `SHARED.md:100-103`, not above the instruction.
- Required: point at the shape explicitly.
- Status: open.

**F6 — Splitter matches `##` inside fenced code blocks.**
- Proof: `tools/plan_split.py:18,31-40` matches `^## ` with `re.M`, fence-unaware. Repro: a plan
  with a fenced `## Slice Z - Fake` produced `fake/PLAN.md` and removed that line from `SHARED.md`.
  No checked-in docs were corrupted.
- Required: fence-aware parsing plus a regression test, or a written reason in the changelog.
- Status: open.

### Checked and clear

- TDD: 12/12 pass at head; red reproduced with a stub (10 `NotImplementedError`, two CLI assertion
  failures).
- Architecture: no `src/` changes, no package/project references, no NAudio/OggVorbisEncoder leakage.
- `python tools/plan_check.py` → `pass` (see F4 caveat).
- Scope: `.gitattributes` is no longer in the PR diff because master advanced to `52cb505`;
  `.gitignore:9-12` ignores Python bytecode.

## 2026-11-22 — re-review at head `9c13104` (base `52cb505`): good

Re-ran the `qa` review against the live PR head after the fix commit. Every finding from the
`c09b054` review was independently re-verified against `9c13104` (via the GitHub contents API,
not the local tree). All findings are fixed; none remain open.

- F1 (changelog missing): fixed in `650df42` — `CHANGELOG.md` carries the dated `### Added`
  entry with `(#22)`. Verified in the head snapshot.
- F2 → issue #25 (closed): `README.md` and `voice-concurrency/STATUS.md` now state Slice A
  lives on `feat/voice-concurrency` (pushed at `29aa0c6b`), unmerged; the "landed"/"not pushed"
  claims are gone. Verified in the head snapshot.
- F3 → issue #26 (closed): one slice-folder convention (folder with `PLAN.md` from the split;
  `STATUS.md`/`slice.md` when the slice starts) stated identically in `README.md`,
  `SHARED.md`, and `plan/01-vnext/overview.md`; matches the shipped tree.
- F4 → issue #27 (closed): `plan/01-vnext/phase-01-vnext-slices.md` exists (template shape,
  ID range reserved in the overview); `tools/plan_check.py` now link-checks `docs/plans/`
  and tolerates `file:line` backtick references.
- F5 → issue #28 (closed): `AGENTS.md` names the per-slice shape and links `docs/plans/vnext/`;
  no dangling "above".
- F6 → issue #29 (closed): `_parse` is fence-aware (`FENCE_RE`, tracked ``` / ~~~ fences);
  regression test `test_fenced_heading_is_not_a_section` written red first, then green.

Verification at `9c13104`: `python -m unittest discover -s tools/tests` 13/13;
`python tools/plan_check.py` → `pass`; `dotnet build Duack.slnx` clean;
`dotnet test Duack.slnx` 293+15+28+43 green.

Verdict: **good**. Human sign-off (perception, "does it sound right") remains out of scope for
agents and is not required for this PR — it is tooling and docs only.

## 2026-11-24 — slice F recording review at head `c74d3c0`: good

Pre-PR `qa` review of the working diff that records slice F (bus unification, #36) in the
plan workspace before any implementation: `docs/plans/vnext/bus-unification/PLAN.md` (new)
plus the slice F row in `docs/plans/vnext/README.md`. Docs only, no code, no public API.

- Head at review: `c74d3c0` (base `master`)
- Verdict: **good** — diff contains exactly the two claimed files (37 insertions, no quiet
  scope); PLAN.md faithfully carries issue #36's problem, seven scope bullets, non-goals,
  gates M/D and acceptance criteria with nothing dropped or added beyond the issue; every
  relative link resolves; quoted claims verified line-by-line against `user-buses/slice.md`
  (qa verdict lines, D1–D5), `user-buses/review-structure.md` (W1/W2, Non-work list),
  `user-buses/STATUS.md` (Gate 2), `user-buses/PLAN.md` ("per-bus readback of the stages"),
  and `SHARED.md` (§0/§3/§8/§9 citations); slice lettering F does not collide with A–E and
  contradicts no SHARED.md §11 sequencing reference; `STATUS.md`/`slice.md` correctly absent
  per the start-the-slice convention; walk test passes from the files alone;
  `python tools/plan_check.py` → `pass`.
- Non-blocking, fixed in the follow-up commit carrying this record:
  - "Docs ride in the same PR (SHARED.md §8)" cited the wrong section — the discipline is
    §9 (preview-API, matching skills updates). Corrected.
  - D1 attribution pointed at review-structure.md §4; D1 is recorded in §3, §4 holds the
    Non-work list. Corrected to name both.
- Non-blocking, left as-is: the pre-existing slice E README row says "needs bus tree" while
  D1 records hierarchy as rejected — wording predates slice F and is maintainer scope.

The same follow-up commit adds the slice F checkbox (`(#36)`) to
`plan/01-vnext/phase-01-vnext-slices.md`, which the review caught as missing from the
original recording.

## 2026-11-25 — slice F phase-gate review of `feat/bus-unification` (`c74d3c0..8facac5`): good

Full plan-phase PR-gate `qa` on the whole slice F working diff (14 commits, 32 files,
+1127/−190 against `master`) before any PR opens. Contract: `bus-unification/PLAN.md`,
constrained by issue #36, `user-buses/review-structure.md` D1–D5, and `slice.md` D6–D26.

Evidence run independently by the reviewer: `dotnet test Duack.slnx` 420/420 green across
all four test projects; `samples/Duack.Sample.Web` builds clean; `python tools/plan_check.py`
→ `pass`.

Verdict **good** — no blocking findings: every scope bullet implemented (config table,
unified resolver, the `"sfx"` fold with `BREAKING CHANGE` footer as a single-line revert
unit pinned both ways, `Views` duck readback, web per-bus gain nodes, routing unchanged);
non-goals respected (no parent/solo/snapshots/effects, ctor signatures unchanged D7, no
per-bus player settings); all slice C pins hold with equivalent coverage (W1/W2,
`BusFellBack`, both `ZeroEffectiveGain` cases, ref-counted holds, composition order);
changelog entries match behavior with dated `(#36)` refs; commit discipline clean;
SKILL.md/README verified against the compiling API with no planning vocabulary leaked;
core purity intact (empty-cache restore passes upstream); recorded deviations (D13, D18,
surface re-types) properly decisioned and changelogged. Checkbox correctly unticked —
pending the human Gate D listening on both backends.

Non-blocking findings, applied in the follow-up commits carrying this record:
- CS8602 null-deref in the web sample's new `M`/`N` handlers → fixed with the file's
  existing `_sfx!` idiom; sample builds warning-clean.
- BOM introduced in 20 diff files (three more carried it on master, left untouched) →
  stripped; trailing newlines restored.
- `SampleAudio`'s Linq usage was implicit-usings-dependent → explicit `using`.
- `buses` SKILL.md stated custom-bus creation only via a code comment → an explicit
  sentence added in Setup (maintainer feedback during review).
Fourth observation (slice decisions recorded in preceding `docs(plans)` commits rather than
inside each work-item commit) left as-is: it matches master's established practice
(d547980, 78195d8) and each decision names its work-item commit explicitly.

## 2026-11-25 — slice F phase-gate re-review of the grown diff (`8facac5..5a9592e`): good

Re-review before the slice F checkbox tick, after five maintainer listening rounds and the
fixes they demanded (D27–D31: no-bleed KO, entry cues on old screens, non-interactive heads,
asset-sized beats, web warm-up). Reviewer: same `qa` session as the phase-gate review
(full prior context); delta scope deep-checked, full-diff gates re-verified.

Evidence run independently: `dotnet test Duack.slnx` **427/427 green** (329+21+34+43);
`samples/Duack.Sample.Web` builds with 0 warnings (the two earlier CS8602 are gone);
`python tools/plan_check.py` → `pass`; keyboard remnant grep clean on both story heads
(`Advance`/`Restart` called by no head, matching the D29 changelog claim).

Verdict **good** — no blocking findings: the delta adds no unplanned library scope
(`src/Duack` changes are BOM-strip only; behavior change confined to the sample core,
the KNI adapter seam, and changelog, exactly what the listening rounds demanded); the
beat machine is coherent (all four flags reset on `Restart`/`EnterBattle`, beats unskippable,
full-loop pin asserts no frame mixes a cue with a scene or music switch); `IWebAudioNative`
growth (`WarmHttpCache`, `ReleaseAllBuffers`) is changelogged per the D20 pattern with
dispose semantics pinned; every delta surface has a dated `(#36)` changelog entry that
matches the mechanics; customer docs carry no planning vocabulary and their examples compile
against the current API; commit discipline holds (one change per commit, `Refs: #36`, cliff
types parse); the earlier non-blocking findings (BOM, newlines, CS8602, implicit Linq) all
addressed.

Non-blocking observations from this round, applied (`d5a273d`) or recorded: the
`STATUS.md` open-questions closure and this record ride the tick commit; the one-line
brace/attribute pair in `WebAudioSfxBackendTests` and the web README's "Start story"
naming fixed beforehand; the WAV-header pin's location-sensitive lookup recorded as the
accepted tradeoff of sizing beats from the actual assets (D30).

Ruling: the slice F checkbox may tick — all agent-verifiable acceptance criteria green
(427 tests incl. wrapper-equivalence and both-way fold pins), deferrals honestly recorded
(per-bus voice counts, bus-targeted-duck validation), and the human listening obligations
met and decisioned by the maintainer across five rounds. The tick, the README row flip
to landed, and `STATUS.md` closure land as one commit with this record, per the plan-phase
gate; nothing in it is code, so no changelog entry attaches.


## feat/voice-concurrency — Slice A — voice concurrency limiting (resumed 2026-11-25)

- Reviewed: 2026-11-25
- Head at review: the branch rebased onto `master` this session (`06a67fa`…`3a2a0ba`, plus the
  fixes below)
- Base: `master` (`9029c12` — the bus-unification fold, #37)
- Verdict: **good** — after in-session fixes; Slice A remains unmerged pending the human
  listening check (#38)
- Reviewer: agent (`/pr-review` gate run without the OpenCode harness; qa criteria applied
  from AGENTS.md — the diff against the slice PLAN is the contract)

### In-session fixes (blocking findings, all verified)

**F1 — Branch conflicts with the landed bus unification (#37).** `git merge-tree` reported
content conflicts in `CHANGELOG.md`, `src/Duack/AudioConfig.cs` and `src/Duack/SfxManager.cs`;
the branch predated #37 (old `Dictionary<string, float>` user buses vs the flat
`BusConfig` table). Rebased onto `master`; in `PlayDetailed` the bus-unified composition
(`_buses.Resolve(BusNames.Master).Gain * resolution.Gain * _music.DuckRatioFor(...)`) is kept
and the limiter admission, zero-gain short-circuit (before the limiter — a mute/zero play
consumes no slot, reporting `Played` + `ZeroEffectiveGain` exactly as master does) and the
additive `PlayDetailed`/`LastPlayResult` API sit on top. Suite green after the rebase
(440 tests: 342 + 34 + 21 + 43).

**F2 — Stale pre-split slice doc.** The branch still carried
`docs/plans/vnext/slices/A-concurrency.md`, referencing the deleted
`docs/plans/vnext/PLAN.md §4`; it duplicated `voice-concurrency/` (removed in `ff47a4f`).

**F3 — Missing override pins.** The limiter honored per-cue `DurationSeconds`/`StealingPolicy`
but no test pinned either at the limiter level. Added
`Per_cue_lifetime_and_policy_overrides_win_over_the_defaults` (passes; coverage pin, no
production change).

### Verified against the slice PLAN acceptance

Caps enforced at exact boundaries with the victim sequence asserted (oldest default, quietest
with oldest tiebreak, priority refuse/steal at `<=` the weakest); per-cue cap override over
global; every refusal reported (`UnknownCue`/`RejectedBelowPriority`/`BackendRefused`) with
`LastPlayResult` readable for plain `Play` callers and `ActiveVoiceCount` for HUD readback;
backend refusal releases the reserved slot; unknown cues never touch the limiter; CHANGELOG
entry, `duack-skills/concurrency/SKILL.md` and the dedicated desktop example present.

### Non-blocking / still open

- The human listening check on `Duack.Sample.Concurrency` (maintainer; #38 criterion).
- `PlayDetailed` collapses a zero-gain play into `Played` (master's inherited semantics —
  reported via `ZeroEffectiveGain`); a distinct outcome member would be more honest in the
  detailed API if the maintainer wants it.
- The cross-platform follow-up (web `Update(dt)` wiring, audible-stealing seam) landed on this
  branch in the follow-up commit of 2026-11-25 (#38): additive `ISfxVoiceControlBackend` seam,
  desktop/web implementations, web-head limits + `Update(unscaledDt)`. Web audible verification
  remains a browser-listening obligation; the JS audio graph is pinned at bridge-call level only.


## feat/voice-concurrency — full re-review after follow-up + rebase (2026-11-25, second pass)

- Reviewed: 2026-11-25
- Head at review: `28dee53` (branch fully rebased onto `origin/master@7b56ce7` — bus unification
  #37 and changelog-convention #39 both in; the audible-stealing follow-up, clickable buttons,
  docs-writer rounds and de-slicing all landed)
- Base: `origin/master`
- Verdict: **good** — one real defect found and fixed in this pass; analytics below re-verified
  against the live head

### Defect found and fixed this pass

**JS bridge id-map corruption (fixed in `webaudio-sfx.js`).** `playSource`'s `onended` closure
deleted `nextSourceId` (the mutable module counter), not the id of the source that ended:
after any voice ended naturally, the latest source's mapping was deleted, so a later
`StopVoice(handle)` for a still-playing voice could no-op — audible stealing silently failing
on the web head. Fixed by capturing `const id = nextSourceId++` at creation. The C# seam tests
pin the bridge call contract but cannot exercise the JS graph (the honest-subset limitation
already recorded for the web backend); this defect is exactly the class of bug that pattern
cannot catch, and the browser listening check remains the real verification.

### Re-verified in this pass

- Diff-vs-contract: the branch implements the slice PLAN (caps, policies, per-cue overrides,
  observable results, dedicated example) plus the recorded cross-platform follow-up (seam, web
  wiring); no unplanned scope. Merged `PlayDetailed` flow verified end-to-end: bus composition
  (master→bus→mute/pause→duck) → final clamp → zero-gain short-circuit (event + `Played`, no
  backend call, no slot) → limiter acquire (refusals reported) → steal-stop via the seam →
  tracked/plain play → slot release on backend refusal → duck pulse.
- Consumer-surface hygiene per the #39 rule: no slice/phase/ADR/decision identifiers remain in
  `src/`, `tests/`, `samples/`, `duack-skills/` or this branch's changelog entries
  (case-insensitive scan). Master's own "D5"/"Gate D fold" comment in `SfxManager.PlayDetailed`
  predates this branch and was left untouched.
- Changelog claims match the code, including "registry cleaned on onended/stopSource/StopAll"
  (true after the JS fix above) and the `IWebAudioNative` implementor contract note.
- Green: build 0 errors, 450 tests (348+38+21+43), both sample projects build (web explicitly,
  it is out of the solution), `python tools/plan_check.py` → `pass`.

### Still open (unchanged, maintainer-owned)

- Human listening: `Duack.Sample.Concurrency` (PLAY/MANY/STOP; now also judging that stolen
  voices audibly stop) and the browser check of the wired web head.
- Ruling wanted: `PlayDetailed` reports zero-gain plays as `Played` (master semantics).


## feat/voice-concurrency — final PR-review gate (2026-11-25, third pass)

- Reviewed: 2026-11-25
- Head at review: reviewed at `1a5ed3a8` with the AGENTS.md/web-comment fixes in the working
  tree; those fixes (plus this record) land in the follow-up commit, so the verdict's head is
  the commit carrying this entry. 20 commits over `origin/master` `7b56ce78`; 29 files,
  +1489/−59
- Base: `origin/master`
- Verdict: **good — PR-ready.** All agent-verifiable slice criteria and follow-up items pass;
  the two human checks remain maintainer obligations and are not ticked.

### Checks in this pass

- Sweep of the full tracked diff (all 29 files) against the slice PLAN and the recorded
  follow-up: caps, policies, per-cue overrides, observable results, dedicated example, seam,
  web wiring, docs, changelog — no unplanned scope, nothing incomplete in the diff itself.
- Hygiene scan forced over every git-tracked file (previous scans accidentally included
  build-output directories and missed bare "slice" in three comments): zero planning-vocabulary
  or conflict-marker hits outside the planning workspace, the plan-tooling docs, and master's
  pre-existing changelog lines — all of which are the vocabulary's legitimate home per #39's
  own text. Found and fixed in this pass: "Slice A" in AGENTS.md's sample listing and two
  "(PLAN addendum)" references in the web-head comments (now `#38`).
- Consumer-facing surfaces (docs-writer rules): README sample table now lists the demo;
  config skill's See-also now routes to `buses` and `concurrency`; button labels are the
  vocabulary-free PLAY/MANY/STOP; the skill doc claims only numeric observable behavior
  (counter never exceeds 08) and explicitly defers the audible verdict to the human check.
- JS bridge re-read after the id-capture fix: sourcesById is keyed by the captured per-source
  id, cleaned on natural end, stopSource, and stopAll; StopVoice no-ops on unknown/stale ids.
- Verification: solution build 0 errors/0 warnings; 450 tests green (348 + 38 + 21 + 43);
  web sample builds explicitly (solution-excluded by design); plan_check → pass; plan tool
  unittests → OK.

### Maintainer obligations before merge

- Human listening: `Duack.Sample.Concurrency` (PLAY fires one cue; MANY fires 50 overlapping
  cues against the cap — judge whether stolen voices audibly stop; STOP resets); browser check
  of the wired web head (user-gesture start, worst-moment standard).
- Optional ruling: `PlayDetailed` reports zero-gain plays as `Played` (inherited master
  semantics; `ZeroEffectiveGain` is the report channel).

## feat/spatial-sfx — restart review of the unmerged slice B work (2026-11-25): blocked

- Head at review: `d4a1a23` (merge of `master` into `feat/spatial-sfx`)
- Reviewer: `qa` subagent, run ahead of the slice B restart on #34.
- Verdict: **blocked — do not merge, do not resume from it.** The slice restarts
  fresh from `master` on `feat/positional-sfx`.

### Blocking

**F1 — the branch tip's tests pin an API its own tree does not contain.** The merge
`d4a1a23` resolved `SfxManager.cs` in favor of master, dropping `f8d22ee`'s entire
positional wiring (`SetListener`/`PlayAt`/`UpdatePosition`/`IPositionalSfxBackend` absent
from the tip), while `SfxSpatialTests.cs` still calls them and the changelog claims they
shipped. Verify: `git show feat/spatial-sfx:src/Duack/SfxManager.cs | grep -c PlayAt` -> 0.

**F2 — the changelog documents phantom adapter features.** The 2026-11-23 entry claims
MonoGame `IAudioInstance.Pan` application and a KNI `playPannedSource`/`StereoPannerNode`
bridge that exist in no commit (`git grep -i playPannedSource feat/spatial-sfx` matches
only CHANGELOG.md).

### Carried into the restart design

- A zero-gain positional play consumed a limiter slot (the mute floor must release it).
- The cross-backend parity claim was false: desktop `SoundEffectInstance.Pan` is a linear
  platform taper, web `StereoPannerNode` is constant-power; the restart records the
  difference (STATUS.md) instead of asserting agreement.
- The dead `SetCueMix` seam keyed live re-mixing by cue name, so two overlapping voices
  of the same cue re-mixed as one; re-mix is restarted per voice handle.
- Non-finite positions propagated unguarded into the pan curve.
- Surface cut to the slip-rule defaults: two distance models (linear, inverse) and two
  pan knobs (`PanSaturation`, `PanDistance`).

Salvaged in spirit and re-derived from scratch: the `SpatialMath`/`SpatialConfig` shapes
and their SHARED section-12 test properties, the ADR-11 input-seam API, and the web voice
lifecycle pattern (onended disconnect + tracked id map) the panner calls layer on.

## feat/positional-sfx — slice B restart phase-gate review (`7cb71c6..26df41e`, 2026-11-25): good

- Head at review: `26df41e`
- Reviewer: `qa` subagent; ran `dotnet test` (393 CodeOnly/JsonRoundTrip, 43 adapters, all
  green) before ruling.
- Verdict: **good.** The restart resolves every blocking finding of the previous entry:
  the mute floor composes to zero before the limiter (no slot consumed, reported through
  `ZeroEffectiveGain`), positional gain rides the unified bus chain and re-mix re-resolves
  it live, re-mix keys by voice handle (two overlapping same-cue voices independent), the
  remix-record map is pruned at 2× the assumed voice lifetime, and the JS bridge is one
  leak-free contract in both shipped copies.
- Non-blocking caveats recorded: desktop pan reproduces through the platform's linear taper
  vs the web constant-power law (documented, unquantified); stereo correctness at
  `|pan| -> 1` rests on the human-listening gate (open on #34); per-voice bus re-resolve in
  `RemixVoiceNow` is fine at current voice counts, a note if they grow.

## PR #45 — docs: resync slice B plan state with merged #41, retarget acceptance remainder to #44 (2026-11-25): good

- Head at review: `3c0f6c8` (commits `9ab6fbe`, `3c0f6c8`), base `master`.
- Reviewer: qa pass per `.opencode/commands/pr-review.md`; CI `build-and-test` green, `plan_check` pass.
- Verdict: **good.** The three-file resync is accurate against the live state: #41 merged
  2026-11-25, #34 closed, the phase checkbox keeps #34/#41 and names #44 for the remainder,
  the README slice B row and the STATUS.md "Awaiting" heading both retarget #34 → #44, and
  no code is touched. Both commits end with `Refs: #44`.
- The same PR adds the qa-verdict checkbox rule (AGENTS.md rules of engagement,
  pr-review.md step 6): a good verdict that completes a phase checkbox lands a small docs
  commit ticking it and moving its plan index row; boxes with remaining acceptance
  (listening, samples) stay unticked. Consistent with "a state changed but no file did
  not happen"; not ticked here because PR #45 completes no checkbox.
- Non-blocking observations, pre-existing on master and out of scope here: the phase doc
  ticks Slice C `[x] (#31)` while the README slice row still reads "in progress" after the
  Gate 2 adoption note; Slice E has no issue number on its checkbox
  (`plan/01-vnext/phase-01-vnext-slices.md`) and the index row for E in this doc says
  "draft", both worth their own resync pass.

## PR #48 — docs: issue titles follow Conventional Commits, never slice names (2026-11-26): good

- Head at review: `c63efdc` (base `master`); re-reviewed at `48a59c4` after the
  blocking finding was fixed plus the recorded-verdict commit.
- Reviewer: qa pass per `.opencode/commands/pr-review.md`; CI `build-and-test` green
  at `c63efdc`, `plan_check` pass.
- Blocking finding (fixed): the PR shipped with no backing issue and no
  `Refs: #<issue>` footer, against CONTRIBUTING.md PR rule 1 ("An agreed issue
  first, except typos and tiny doc fixes") — verified: the only commit `c63efdc`
  had no footer, and no open issue covered the change. Fix: work-item #49 opened
  (titled in the new conventional form it introduces) and the commit amended to
  end with `Refs: #49`.
- Verdict: **good** on content. The rule is stated
  identically in all four guidance files (`AGENTS.md` checkbox paragraph,
  `CONTRIBUTING.md` Commits, `plan/plan.md`, `plan/_templates/phase.md`) —
  consistent with how the slice-folder convention is stated (cf. #26) — and the
  .github/ISSUE_TEMPLATE hint carries the example, so the planner that reads any
  one of these files now cannot default to the slice name. Live retitles
  verified: #46 → `feat(mix-states): author the mix-state spec and implement`,
  #44 → `feat(2d-spatial): finish acceptance — positional sample on both heads,
  human listening, and resync plan state`.
- Checked and clear: no code touched; docs-only path, so the desktop/web
  acceptance rule does not apply; line lengths in the edited paragraphs match
  each file's existing wrapping; `plan_check` pass; templates' YAML frontmatter
  still parses (quoted `about:` strings).
- Non-blocking: the sentence in `AGENTS.md` self-references AGENTS.md's own
  slice-name ban, which reads circular in a file that is itself the rule source,
  but is accurate and harmless.

## PR #47 — feat: named mix states (core), slice E start

- Reviewed: 2026-11-26
- Head at review: `d39895422209a3ae2fbd4b1a990ffc647775c75d`
- Base: `master`
- Verdict: **good**
- Reviewer: `qa` pass against `.opencode/agents/qa.md`; blocking candidates independently verified on the head (CI `build-and-test` green at 39s — the tests the sandbox could not run)

### Blocking

- (none)

### Medium

**F1 — PR body would auto-close the tracking issue before acceptance is done.**
- Rule: workspace convention (slice B precedent — the acceptance remainder got its own open issue #44); `AGENTS.md` changelog/issue discipline.
- Proof: the PR #47 body ends with `Closes #46`, so merging would close #46 while the slice's acceptance remainder (two-backend sample, human listening) is still open and recorded in `mix-states/STATUS.md`.
- Required: reword the PR body so #46 stays open, or retarget the remainder to a #44-style issue.
- Status: fixed — PR body reworded the same day; the remainder stays on #46.

### Low

**F2 — Red-first TDD not provable from the commit shape.**
- Rule: `AGENTS.md:21-30` (write the failing test first, confirm red).
- Proof: `efd90d0` adds tests and implementation in one commit, so no file-only reader can confirm the tests were red before the code existed; the session that wrote them wrote them first but persisted nothing of the red run (no local SDK existed to run one).
- Required: nothing for this PR; the pattern to prefer is a red-test state observable in history (green CI on a test-only commit, or the commit message recording the observed red).
- Status: open (informational).

**F3 — `AudioConfig.MixStates` setter's null fallback drops the Ordinal comparer.**
- Proof: `src/Duack/AudioConfig.cs` — setter builds `new Dictionary<string, MixStateConfig>(StringComparer.Ordinal)` only on null; a hand-assigned non-Ordinal dictionary is accepted as-is, unlike the field initializer.
- Required: none for this PR (authoring is builder-only, Ordinal); note for any future hand-composition.
- Status: open (informational).

### Checked and clear

- Pure BCL held: no package or project reference added to `src/Duack` (only `System` namespaces; `MusicManager.Buses` and all mix-state surface are additive, no preview-breaking change — the changelog entry says so accurately).
- Changelog: dated `#### 2026-11-26` under `### Added` with `(#46)`, matching the diff.
- Tests targeted and green: `tests/Duack.Tests/CodeOnly/MixStateTests.cs` pins authoring/clamping, instant apply on both mixers, omitted buses untouched, the §12 one-pole closed form (`tau = duration / ln(1/SettleEpsilon)`), monotone easing settling exactly at the duration, telemetry, loud `UnknownState`, composition order (state target = bus volume, duck live on top, player slider layers after), player-settings carryover, and the `MusicManager.Buses` readback; CI `build-and-test` pass at the reviewed head.
- Edge cases: unknown state names (reported, mix untouched), NaN and zero/negative duration (NaN/≤0 ease = instant apply), state naming a bus missing from a mixer (the `SetBus` authoring asymmetry, slice D2), a transition restarted while running (recaptured from current volumes).
- Hot path: `MixStateManager.Update` allocates nothing per frame.
- Plan-phase gate: the slice E checkbox stays unticked on purpose — the verdict clears the core but acceptance items remain (two-backend sample, human listening), so per the `/pr-review` rule nothing is ticked and the remainder stays on #46 (mirroring the #34 → #44 retarget).
- Walk test: `tools/plan_check.py` prints `pass`; `docs/plans/vnext/README.md` slice E row and `mix-states/STATUS.md` describe the true branch state.

## PR #61 — fix(mix-states): interrupted transitions report the interrupted target as FromState (2026-11-27): good

- Reviewed: 2026-11-27
- Head at review: `118fd1949950c3abd6b9e5e502074e171ec4e14c`
- Base: `master`
- Verdict: **good**
- Reviewer: `qa` pass against `.opencode/agents/qa.md`; findings independently verified on the head (CI `build-and-test` green at 35s — the tests the sandbox could not run, no local SDK)

### Blocking

- (none)

### Checked and clear

- Fixes the #47 QA finding (#60): the repro test `TransitionTo_InterruptingAnInFlightTransitionReportsTheInterruptedTargetAsFrom` in `tests/Duack.Tests/CodeOnly/MixStateTests.cs` fails on master (mid-transition `CurrentState` is null, so `FromState = CurrentState` writes null) and passes with the fix.
- The fix `FromState = ToState ?? CurrentState` is behavior-preserving for every pre-existing path: `ClearTransition()` nulls both telemetry fields together and `ApplyState` sets `CurrentState` before clearing, so `ToState` is non-null exactly when a transition is in flight — a fresh `TransitionTo` from a settled state still reports the settled state, NaN/≤0 durations still route to `ApplyState`, an unknown state name still returns early touching nothing, and completion in `Update` still nulls `FromState` outside a transition (pinned by the existing monotone-settling test).
- Regression risk: the only repo readers of `FromState` are the property itself and `duack-skills/mix-states/SKILL.md:41` ("null outside a transition"), which stays true; the XML doc on the property now states the interruption semantics.
- Changelog: dated `#### 2026-11-27` under `### Fixed` with the repro test name and `(#60)`, matching the diff.
- Architecture: no package or project reference added to `src/Duack`; pure BCL change.
- No plan-phase checkbox completes here (slice E's acceptance remainder stays on #46), so nothing is ticked per the `/pr-review` rule; the PR closes #60 on merge.
- Test idea (informational, not required): a double-interrupt chain (calm → combat, interrupt with calm, interrupt again with combat) to pin that the second interrupt reports the first interrupt's target as `FromState`.


## PR #58 — fix(music): call-level fadeInSeconds outranks the track's authored fade

- Reviewed: 2026-11-27
- Head at review: `dd74fac27495b50f8b3fec84b9cf13e148d814e3` (master merged in after #61 landed)
- Base: `master`
- Verdict: **good**
- Reviewer: `qa` pass against `.opencode/agents/qa.md`; red-first claims independently re-derived against the old code (no local SDK — CI `build-and-test` green at 30s is the runner, on the combined head)

### Blocking

- (none)

### Checked and clear

- Red-first re-derived: under the old code `Update` overwrote the call's 0.8f with the track's 0.4f before `BeginTransition` consumed it (test 1 red: the transition ran 0.4f), and a same-track re-request's 1.0f survived into the successor transition of the next `Next()` (test 3 red: 1.0f, and 1.5f on the sequenced backend, against the expected 0.5f). The new unconditional assign + consume-or-discard closes both.
- Precedence chain: call-level > track-level > `CrossfadeSeconds`, matching how the call already outranked the config-level default; a null call lets the track fade apply (test 2 pins the fallback).
- No interaction with #61's `FromState` fix: different file (`MixStateManager.cs` vs `MusicManager.cs`); the merge was clean and CI ran on the combined head.
- `OnBackendTrackEnded`'s override reads (the repeat-Track loop restart) predate this PR (#57); the PR's null-out only narrows the override lifetime — it removes the old leak path rather than adding one.
- Changelog: dated `#### 2026-11-26` under `Unreleased → Fixed` with the repro test names and `(#52)`.
- Docs: `MusicManager.Play`'s `fadeInSeconds` param doc now states the precedence; the playlists skill's "overrides track fade" claim is now true.

## PR #63 — fix(mix-states): ease each mixer from its own current volume (#46) (2026-11-27): good

- Reviewed: 2026-11-27
- Head at review: `0e029e5500ea436845206ce0eaec9b1d2055769e`
- Base: `master`
- Verdict: **good**
- Reviewer: `qa` pass against `.opencode/agents/qa.md`; findings verified on the head (CI `build-and-test` green at the reviewed head; full suite re-run in the dogfooding sandbox)

### Blocking

- (none)

### Checked and clear

- **Fix correctness:** `TransitionTo` now captures one start map per `BusMixer`
  (`src/Duack/MixStateManager.cs:36`, `:126-137`) and `Update` eases each mixer from its own
  captured value (`:154-171`). The repro test
  `MixStateTests.TransitionTo_EasesEachMixerFromItsOwnCurrentVolume` fails on master (second
  mixer eased 0.2 → from the first mixer's 1.0: 0.73 instead of 0.69) and passes with the fix.
- **Empty-mixer edge case:** zero mixers produce an empty `_starts` array; `Update`'s loop writes
  nothing — identical to the old behavior (the old code captured 0f starts it never wrote).
- **Interrupt path:** an interrupting `TransitionTo` re-captures per mixer before easing
  (covered by the existing `TransitionTo_InterruptingAnInFlightTransitionReportsTheInterruptedTargetAsFrom`,
  unchanged and green); the per-mixer fallback in `Update` (`_mixers[i].VolumeOf(bus)`) reads the
  right mixer's live value when a start is missing.
- **State/timing:** same SetBus write pattern and `Changed` event ordering as before; the
  finished-check-then-write boundary is unchanged (one large delta still settles exactly at
  duration, pinned by the monotone test).
- **Regression risk:** `_starts` is private to `MixStateManager`; no public surface changed. The
  only doc mention of the old first-mixer capture was D2 itself
  (`docs/plans/vnext/mix-states/slice.md:12-16`), updated in this PR; the mix-states skill never
  stated the capture rule, so nothing there needs a follow-up.
- **Changelog:** dated `#### 2026-11-27` under `### Fixed` with the repro test name, the observed
  numbers (0.6 → 0.73 vs 0.6 → 0.7) and `(#46)`, matching the diff.
- **Architecture:** no package or project reference added to `src/Duack`; pure BCL change.
- **Consumer verification:** the dogfooding game (monsterprojectweb) pins the diverged-mixer case
  from the consumer side (`MixStateDogfoodTests`, 4/4 against this head); full game suite 1120
  passed, 8 pre-existing failures unrelated to audio.

### Low

**F1 — `TransitionTo` now allocates one small dictionary per mixer per call.**
- Rule: hot-path allocation discipline (`.opencode/agents/qa.md` hot paths).
- Proof: `src/Duack/MixStateManager.cs:130-137` allocates `Dictionary<string, float>` per mixer;
  the old code reused one dictionary via `Clear()`. `TransitionTo` is event-driven (state
  switches), not per-frame, and the per-update loop allocates nothing — so this is acceptable.
- Required: none. If a per-frame transition-retarget pattern ever emerges, reuse per-mixer
  dictionaries (clear + refill) instead.
- Status: open (informational).

### Plan gate

No slice E checkbox completes here — the acceptance remainder (human listening on both heads,
two-backend sample) stays on #46 per `STATUS.md` — so nothing is ticked per the `/pr-review` rule.

## PR #69 — feat(mix-states): state targets become a multiplicative factor layer (#68) (2026-11-28): good

- Reviewed: 2026-11-28
- Head at review: `9eec2f066bfe45cc8f5e345fb9b5bd7470af5dcb`
- Base: `master` (rebased base `49d69c7`; #67 and #71 merged to master after this head's CI run)
- Verdict: **good**
- Reviewer: `qa` pass against `.opencode/commands/pr-review.md`; blocking candidates independently verified on the head via the GitHub contents API (no local SDK in this sandbox — network blocked for installs; CI `build-and-test` green at the head is the runner, matching the #61/#58 precedent)

### Blocking

- (none)

### Medium

**F1 — The "slider write during an in-flight transition survives" pin the PR claims does not exist in the diff.**
- Rule: issue #68 acceptance bullet 2 ("A slider write during an in-flight transition survives (no per-frame race), pinned by test"); `AGENTS.md` TDD discipline; `CONTRIBUTING.md` ("a test that fails before your bug fix and passes after").
- Proof: at head `9eec2f0`, `tests/Duack.Tests/CodeOnly/MixStateTests.cs` contains `SetBus` only at `:64` (slider `0.8` written *before* `ApplyState` — pins the omitted-bus/apply-survival half of #68's bullet 1) and `:236` (master slider written *after* an instant `ApplyState` — the composition pin). No test performs a slider write while a `TransitionTo` is in flight and then `Update`s. The PR body's Verification section nonetheless claims "slider-write-during-transition survival" among the pins. The survival itself is real but only evidenced transitively: `TransitionTo_EasesTheFactorTowardTargetsPerOnePoleFormula` pins `VolumeOf` stays `1f` after a mid-flight `Update`, and the state layer provably only ever calls `SetStateFactor`.
- Required: add the small direct pin (slider `SetBus("music", 0.3f)`, `TransitionTo`, a mid-flight `Update`, assert `VolumeOf` stays `0.3f` and `EffectiveGain` composes `0.3f ×` the eased factor). The behavior already holds, so the test should pass immediately — it converts the transitive argument into the pin #68 demands. Alternatively reword the PR body, but the acceptance asks for the test.
- Status: open.

### Low

**F2 — Dead member left behind: `BusState.EffectiveGain`.**
- Proof: `src/Duack/BusMixer.cs:200` — both former callers (`Resolve`, `Views`) now route through the new `EffectiveGainOf` (`:152`, `:165`, `:192`); no other reference in `src/` or `tests/` (verified by grep at the head).
- Required: delete the property (refactor step of the TDD loop).
- Status: open.

**F3 — Plan-workspace staleness: `mix-states/STATUS.md` still describes the pre-#69 contract.**
- Proof: `docs/plans/vnext/mix-states/STATUS.md` "Open questions" presents the state-vs-slider race as pinned-not-solved ("revisit if a sample or a user hits it") — this PR is the solution landing; the known-limitations line "a transition eases each mixer from its own current volume" describes the volume layer, not the factor layer.
- Required: reword both when #69 lands (or record the resolution); the walk-testable-state rule (`AGENTS.md`) wants plan docs describing the true branch state.
- Status: open.

### Checked and clear

- **Semantics match #68's chain exactly:** `effective = master × bus (authored) × state factor × duck × fade`. The factor is read at effective-gain time via `EffectiveGainOf` (`BusMixer.cs:192`), mirroring the D4 duck pattern (read at snapshot, never stored in bus state); `ApplyState`/`TransitionTo`/`Update` only ever call `SetStateFactor` (`MixStateManager.cs` `WriteTargets`/`Update`), so the authored bus volume is unreachable by the state layer by construction.
- **Acceptance coverage:** #68 bullet 1 pinned (`ApplyState_SetsFactorsWithoutTouchingBusVolumes`: `VolumeOf` stays `1f` on a named bus; `:64` slider `0.8` survives an apply on an omitted bus); bullet 3 pinned (`CompositionOrder_StateFactorThenLiveDuckThenPlayerMaster`: `0.5 × 1 × 0.4 × 0.25`); bullet 4 kept (the existing monotone/settle-at-duration test re-pointed at the factor); bullet 5 done (`BusView.StateFactor` with default `1f`, so positional `BusView` construction in `samples/Duack.Sample.Core/SampleAudio.cs:38` keeps compiling; unknown-state reporting untouched, re-pinned); bullet 6 done (skill + changelog); bullet 7 correctly deferred — the PR note keeps the MonsterProjectWeb human-listening check on #46.
- **Ease math unchanged:** same one-pole closed form and settle epsilon, starts now captured from `StateFactorOf` per mixer (the #63 per-mixer capture carried over to the factor layer, re-pinned by `TransitionTo_EasesEachMixerFromItsOwnCurrentFactor`).
- **`SetStateFactor` mirrors `SetBus` faithfully:** NaN→0, clamp [0,1], bit-exact no-op-on-unchanged, `Changed` only on real change; mid-transition per-frame writes are no-ops once settled, so the `Changed`-event traffic pattern is unchanged.
- **Changelog:** dated `#### 2026-11-27` under `### Fixed` with `(#68)`, symptom-framed like the prior preview-breaking semantic entries in the same section ("Preview breaking: volumes now live in one flat bus table"). The diff's removal of a `#### 2026-11-25` header merges two adjacent same-date subsections — content preserved, no entry lost.
- **Merge interaction with the just-landed #67/#71:** no file overlap (music playback/seek files vs mixer/mix-state files), GitHub reports CLEAN/MERGEABLE at the head. Caveat: the head's green CI ran before those merges landed, so the combined tree's first CI run is on push to master — risk is low given the disjoint files.
- **Issue targeting:** `Closes #68` is correct — #68 is the standalone semantic-change issue; the slice-E acceptance remainder stays on #46 and the phase-doc checkbox stays unticked per the `/pr-review` rule (verdict clears the code, not the human listening).
- **Public API:** additive (`BusMixer.SetStateFactor`/`StateFactorOf`, `BusView.StateFactor`) plus the deliberate semantic change, both stated in the body and changelog.
- **548/548 local-pass claim:** not re-runnable here (no SDK); CI `build-and-test` pass at the reviewed head is the evidence.

### Plan gate

No slice E checkbox completes here — the acceptance remainder (human listening on both heads, the MonsterProjectWeb dogfood re-check) stays on #46 — so nothing is ticked per the `/pr-review` rule. F1 is the one item worth closing before merge; the rest are follow-ups.

### 2026-11-28 — re-review after the #67/#71 merge landed under the PR: good

The predicted combined-tree CI run happened on this PR's own merge commit (`pull_request` CI
builds PR+base) and failed to compile: the #67 work on master and this PR had both extended the
same test fake, `MixStateTests.FakeMusicBackend`, with the same members (`IsPaused`, `Position`,
`Duration`, `SupportsSeek`, `Seek`, `Pause`, `Resume`) at different spots in the file — a clean
text merge, a broken semantic one (the caveat above, materialized). Resolved by merging master
into the branch (`1faafa2`) and keeping the richer recording fake, which already covers every
member master's minimal version adds (`c07699e`); the full failing run listed no other errors.

All three findings from the `9eec2f0` review are now closed at head `c00de5f`:

- F1 (Medium): `MixStateTests.TransitionTo_SliderWriteDuringTransitionSurvives` added (`ebe5d8b`)
  — slider `0.3f` mid-`TransitionTo`, `Update`, pins `VolumeOf` stays `0.3f` and `Resolve`
  composes `0.3f ×` the one-pole-eased factor. The behavior pin #68's bullet 2 demanded.
- F2 (Low): dead `BusState.EffectiveGain` removed (`9175736`).
- F3 (Low): `mix-states/STATUS.md` reworded to the factor-layer contract, the race recorded as
  resolved with the pinning test named (`c00de5f`).

Verification: CI `build-and-test` pass at `c00de5f` on the combined tree (run 46074956237, 46s —
the tests the sandbox still cannot run, no SDK). Verdict: **good**, mergeable.

### 2026-11-28 — docs-writer pass over the PR's prose surfaces: clear after three stale-sentence fixes

Ran the `docs-writer` brief (`.opencode/agents/docs-writer.md`) over every doc surface the PR
touches. Skill, changelog, and the new members' summaries checked out: every skill claim
verified against the code and tests (`Build` clamps targets, the composition chain, omitted
buses keep their factor, per-mixer factor ease, loud unknown-state reporting, `BusView`
readability), frontmatter convention matches the sibling skills, no slice/phase jargon in
consumer-facing docs, changelog category/date/symptom framing and `(#68)` reference correct, and
the entry's wrap width matches the file's existing norm.

Three stale sentences still described the old volume-write contract and were fixed in this
pass:

- `BusMixer` class summary (`src/Duack/BusMixer.cs:15`): the effective-gain formula omitted the
  state factor — now `volume × state factor × (muted or paused ? 0 : 1)`.
- `MixStateManager.TransitionTo` summary (`src/Duack/MixStateManager.cs:108`): "restarts the
  ease from the current volumes" — the ease runs on factors.
- The `_starts` capture comment (`src/Duack/MixStateManager.cs:131`): "starting volume … the
  volume it was actually playing" — the captured baseline is the mixer's own factor.

Flagged, not fixed (pre-existing, repo-wide): the brief's XML doc contract asks every public
parameter for a `<param>` and every returned value for a `<returns>`, but the bus/mix-state API
(`SetBus`, `SetMute`, `ApplyState`, `TransitionTo`, the new `SetStateFactor`/`StateFactorOf`)
documents parameters in prose inside `<summary>`, matching the file's established style. A
file-wide `<param>`/`<returns>` pass is its own change, not this PR's.

## PR #80 — docs: the 02-working-contract initiative and its phase-01 contributing split

- Reviewed: 2026-11-29
- Head at review: `21268b19fc3d7a895fb8e2b77f4d922d34553b6c` (findings raised against
  `9bf2242`, closed in `21268b1` before the verdict)
- Base: `master`
- Verdict: **good**, mergeable
- Reviewer: `qa` per `.opencode/commands/pr-review.md`; every finding verified against the
  live PR diff and the working tree before the fix landed
- Scope: docs-only (AGENTS.md, CONTRIBUTING.md, CHANGELOG.md, `plan/`); no `src/`, `tests/`,
  or `tools/` behavior, so no test obligation attaches (the phase-01 caveat C4 records this
  and the changelog states the docs-only scope)

### Findings (both closed at `21268b1`)

**F1 — Changelog entry did not cover the PR's trailing commits.** Severity: blocking if
shipped as-is. Rule: AGENTS.md changelog discipline — one dated entry covering the change.
Proof: `grep -c worktree CHANGELOG.md` → 0 at `9bf2242` while commit `937a101` adds the
post-merge worktree cleanup rule and trims the code-first detail. Required fix: extend the
2026-11-28 entry. Status: closed — the entry now names the trim, the cleanup rule, and the
moved one-change-per-PR rule (`21268b1`).

**F2 — "One change per PR" lived only in CONTRIBUTING.md.** Severity: medium. Rule: the
initiative's caveat C1 (every review-enforceable rule terminates in AGENTS.md, the
reviewer's constraint source). Proof: `grep -c "One change per PR" AGENTS.md` → 0,
`CONTRIBUTING.md` → 2 at `9bf2242`; the PR restructure moved rule text out of AGENTS.md's
scope without relocating this one. Required fix: state it in AGENTS.md's commit conventions.
Status: closed — AGENTS.md commit bullet now reads "Conventional Commits, one change per
PR, one branch per phase" (`21268b1`).

### Checked and clear

- `python tools/plan_check.py` prints `pass` at every reviewed head.
- Pinned metric (1) verified 0 by the grep pair recorded in the phase doc (TDD procedure,
  package-reference ban, `Refs:` rationale each appear once, in AGENTS.md).
- The circular commit reference is fixed: AGENTS.md owns the convention; CONTRIBUTING.md
  points one way.
- No `src/` or package/project reference touched (the BCL rule cannot be violated by a
  docs diff; verified by the diff's file list).
- No consumer-facing surface regressed: CONTRIBUTING keeps routes, PR expectations, build
  commands, license; `plan_check` link resolution covers every new backticked path.
- Phase-01 boxes ticked in the same commit as the work they describe; the plan index row
  reads In progress until merge, per the rules of engagement.
- Deviation, accepted and recorded: boxes were ticked before this verdict (the rules of
  engagement allow same-commit ticking; the pr-review flow prefers post-verdict ticks).
  No acceptance item remains open: no human-listening or sample gate applies to a
  docs-only phase.

The verdict clears every phase-01 checkbox; the index row moves to Landed when the PR
merges (the merge itself is the last acceptance step).

## PR #82 — docs: the preview-breaking rule in AGENTS.md and the UX style contract

- Reviewed: 2026-11-29
- Head at review: `29eae53` (single-commit PR)
- Base: `master`
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md` (the OpenCode `qa`
  subagent cannot launch in this session; every finding was verified against the live PR
  diff and the working tree)
- Scope: docs-only (AGENTS.md, SHARED.md §9, `docs/style-guide.md`, the `docs-writer`
  brief, `design/ux-law-mapping.md`, CHANGELOG, the phase-02 doc, the plan index); no
  `src/`, `tests/`, or `tools/` behavior, so no test obligation attaches (initiative
  caveat C4; the changelog entry states the docs-only scope)

### Findings

**F1 — The backlog note does not enumerate all 30 catalog laws one by one.** Severity:
low, non-blocking. Rule: the phase-02 box says "full lawsofux.com catalog mapped to
Duack use cases". Proof: `design/ux-law-mapping.md` names 16 laws and folds the
remaining catalog pages into one remainder row mapped on demand. Accepted: the
overview's gap table defines the note's job as "the mapping work is not redone" for
the seven shipped laws' candidates; a literal 30-row table would violate the same
cognitive-load law the guide ships. No change required; the remainder row names the
add-on trigger as the path in.

### Checked and clear

- The preview-breaking rule is stated once, in `AGENTS.md` (the "Preview API
  discipline" architectural bullet, line 47); the SHARED.md §9 line now points at it
  (C1); no other surface restates it.
- The guide holds exactly seven law entries (`grep -c "Citation:" docs/style-guide.md`
  → 7), grouped by use case, with the add-on trigger stated once and the AGENTS.md
  already-implements note at the top; its wording is plain English with audio-domain
  vocabulary only (C3).
- The `docs-writer` brief cites the guide as its style contract without restating any
  law (C1).
- The pinned metric is recorded in the phase doc with its greps; the five boxes are
  ticked and carry their issue (#81); the index row reads In progress until merge,
  per the rules of engagement.
- Deviation, accepted and recorded in the PR body: the plan-index status correction
  for phase 01 (In progress → Landed, true since PR #80 merged) rides along; it is
  plan bookkeeping the walk test requires, not phase-02 scope.
- `python tools/plan_check.py` prints `pass` at the reviewed head; the changelog
  entry exists, dated, referencing #81.

The verdict clears every phase-02 checkbox; the index row moves to Landed when the
PR merges (the merge is the last acceptance step).

## PR #82 (second head) — the D21 style-guide trim

- Reviewed: 2026-11-29
- Head at review: this commit (the trim on top of `29eae53`; the first verdict below
  remains the snapshot of `29eae53`)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md` (same session
  limitation as the first entry; findings verified against the working tree)

### Findings

None. The maintainer's decision D21 trims the guide to the four laws no other rule
owns; the three trimmed laws (Jakob's Law, Postel's Law, the Peak-End Rule) keep
their Duack rules as one-line pointers in `design/ux-law-mapping.md`, each naming
the owning surface, so no rule lost its record — the guide's "only what no rule
owns" note is now literally true. The deviation is recorded as D21 in the phase-02
doc with the rationale; the phase box keeps its original text as plan history.

### Checked and clear

- `grep -c "Citation:" docs/style-guide.md` → 4; add-on trigger still stated once;
  the guide's use-case grouping survives (skills and docs; error messages).
- The changelog entry was reworded to match the four-entry shape, same date, same
  issue reference; the phase-02 metric record states both counts (7 at the first
  head, 4 after D21).
- `python tools/plan_check.py` prints `pass` at this head.

## PR #84 — feat(skills): the duack version stamp, skills changelog, and migration notes

- Reviewed: 2026-11-30
- Head at review: this head (the phase-03 commit plus the post-#82 master merge and the
  F1 fix; the row move for phase 02 rode the merge, recorded as PR #82's acceptance step)
- Base: `master` (includes merged #82)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md` (the OpenCode `qa`
  subagent cannot launch in this session; every finding verified against the working tree)

### Findings

**F1 — A skills-changelog line was dated against its reference.** Severity: low,
fixed at review. Rule: the phase-03 box says one dated line per skill per change.
Proof: the `player-settings` line sat under `## 2026-11-25` while referencing #68,
whose changelog entry is dated 2026-11-28. Fix: the line moved to the 2026-11-28
section, carrying (#68) only. Status: closed in this review pass.

### Checked and clear

- All 15 `SKILL.md` files carry `metadata.duack: 0.1.0-preview.5`
  (frontmatter grep summed = 15) and one intro line naming the field and
  pointing at `MIGRATION.md`; the field rides under the Agent Skills
  specification's `metadata` map (decision D30), so the consumer-tool
  acceptance is spec conformance by construction.
- `duack-skills/CHANGELOG.md` exists, seeded from the flat bus table (#36), the
  "sfx" duck fold (#36), and the mix-state factor layer (#68), each line
  referencing the main entry's PR.
- `duack-skills/MIGRATION.md` exists with old-to-new pairs since 0.1.0-preview.4,
  linked from `duack-skills/README.md`, whose copy instructions state the
  changelog and migration notes ship with the copy on purpose.
- The `docs-writer` brief's surface 2 names the skills and their changelog and
  states the public-API coupling expectation; nothing restates an `AGENTS.md`
  rule (C1); skill prose stays plain English (C3).
- Docs-only scope (C4); the changelog entry exists, dated, referencing #83; the
  phase-03 boxes are ticked in the same commit as the work, metric recorded.
- `python tools/plan_check.py` prints `pass` at the reviewed head (also run
  post-merge-resolution); the plan index carries phase 02 as Landed.

## PR #86 — docs: the api-reviewer subagent, the /decision command, and qa's security section

- Reviewed: 2026-11-30
- Head at review: this head (the phase-04 commit plus the post-#84 master merge and the
  F1 fix; the phase-03 index row rode the merge as PR #84's acceptance step)
- Base: `master` (includes merged #82 and #84)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md` (the OpenCode `qa`
  subagent cannot launch in this session; every finding verified against the working tree)

### Findings

**F1 — `qa`'s security section cited a guide page the D21 trim had emptied.**
Severity: medium, fixed at review. Rule: C1 — a cited rule statement must exist where
the citation points. Proof: `.opencode/agents/qa.md` said the trust-boundary wording
"is Postel's Law as `docs/style-guide.md` states it", but after the maintainer's D21
decision (PR #82, second head) the guide no longer carries a Postel entry — the guide
itself now points at `qa`'s security section as the owner. Fix: the brief states the
wording itself (liberal within a format version, strict at the boundary) and owns it;
the mapping note remains the law's other citation. Status: closed in this review pass.

### Checked and clear

- `.opencode/agents/api-reviewer.md` exists, read-only with edit denied exactly like
  `qa`'s permissions block, carrying the six required checks (breaking-change audit
  against the preview-breaking rule, naming/overload consistency, AOT/source-gen
  constraints, XML doc completeness, skills-changelog coupling, trust-boundary
  flagging); it states it is a second lens, not a gate replacement (D40).
- `.opencode/commands/decision.md` exists with the reality-test classification, the
  auto-approve pre-filter, options-with-evidence, one filing place, and C5 citations;
  both FlatRedBall2 patterns adopted by citation.
- `AGENTS.md`'s agent list covers four subagents and two commands with launch
  conditions, without restating brief content (C1).
- The phase-04 metric is recorded (4 subagents, 2 commands, security section
  present) with gotcha G40 keeping the first `api-reviewer` verdict honestly
  open; the dated references read 2026-11-30, the landing day.
- Docs-only scope (C4); the changelog entry exists under the 2026-11-30 subsection,
  referencing #85; `python tools/plan_check.py` prints `pass` at the reviewed head.


## PR #86 (final pass) - re-verify at `6b0c4bb` before merge

- Reviewed: 2026-11-30
- Head at review: `6b0c4bb` (the two post-verdict commits: the qa.md F1 fix and the
  phase-04 record's docs-writer pass)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md`

The full diff against current master (8 files, +199/-14) re-read top to bottom:
`api-reviewer.md` (edit-denied, six required checks, second-lens scope), the
`/decision` command (reality-test classification, auto-approve pre-filter, C5
citations), `qa`'s security section (owning the Postel wording), the
four-subagent/two-command list in `AGENTS.md` without restating brief content (C1),
the phase-04 doc (metric recorded, D40/G40, dates on 2026-11-30, the Landed record
naming the wording's true owner), the changelog entry under the 2026-11-30
subsection, and the plan index (03 Landed, 04 In progress).
`python tools/plan_check.py` prints `pass`; tools tests OK; the PR is
MERGEABLE/CLEAN at `6b0c4bb`. No new findings.


## PR #88 - feat(tools): workspace hygiene pass and mechanical drift checks in plan_check

- Reviewed: 2026-11-30
- Head at review: this head (the phase-05 commit plus the post-#86 master merge and
  this verdict; the phase-04 index row rode the merge as PR #86's acceptance step)
- Base: `master` (includes merged #82, #84, #86)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md`, with the
  phase-04 additions applied: the security section of `qa`'s brief on this diff, the
  `api-reviewer` launch condition checked, and the `/decision` discipline verified on
  the phase's recorded decisions
- Scope: docs plus Python tooling (`tools/plan_check.py`, `tools/tests/`, the
  workflows, the plan/design/template/AGENTS files); the tool behavior is test-first
  per C4 - the red run (11 errors, checks absent) precedes the green run (24 tests
  OK) in this PR

### Findings

None. The D50/D51/G50 scoping decisions are contested items handled per the
`/decision` discipline: each carries its evidence and is filed in the phase doc's
decisions section, the right place for phase-scoped deviations; the jargon rewords
were unambiguous placements routed straight to the owning surface without records
(the auto-approve pre-filter). The api-reviewer did not launch: the diff touches no
`public` surface (`grep 'public'` over the changed tool files returns nothing),
exactly the launch condition `AGENTS.md` states; gotcha G40 stays open until a
real public-API diff lands.

### Checked and clear

- Security section (`qa`'s new lens): `plan_check.py` is stdlib-only, reads only
  repo files resolved from the checkout root, takes no CLI arguments, deserializes
  no JSON, opens no streams, and touches no network - the untrusted-input surface
  is empty; the workflow runs only the two named Python commands on a read
  checkout.
- Hygiene: `design/deferred.md` template sentence gone; all five `TODOS.md` items
  deleted with per-line verification recorded (issues #25-#29, resolving commit
  `b425f90`); the six vnext index rows audited, no row/tick mismatch, the audit
  recorded.
- The three checks exist in `tools/plan_check.py` (slice-row/tick drift, TODOS
  staleness, jargon) with 11 regression tests in `tools/tests/test_plan_check.py`;
  the red run precedes the green run; `plan_check.py` prints `pass` and the tools
  tests print OK on the merged tree.
- `plan/_templates/phase.md` carries the adopted "Do not load" and "Check" lines;
  `AGENTS.md`'s provenance section cites both adoptions (survived the master merge).
- `.github/workflows/docs-check.yml` runs `plan_check.py` and the tools tests on
  docs-path changes; both `paths-ignore` lists in `ci.yml` carry `tools/**`; the
  changelog and phase-05 record read 2026-11-30.
- The jargon rewords (six changelog, one spatial skill) are in the same commit as
  the check (gotcha G50).


## PR #88 (addendum) - maintainer finding on the workflow paths

- Reviewed: 2026-11-30
- Head at review: this head (the D52 fix on top of the first verdict)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md`; finding raised by
  the maintainer

**F2 - a wholesale tools/** glob in the workflow paths ignored the C# CLI.** Severity: blocking if
shipped as-is. Rule: the dotnet CI exists to build and test `tools/DuackCli`
(`Duack.slnx` includes it; `tests/Duack.Tools.Tests` pins it). Proof: both
paths-ignore lists in `ci.yml` carried the wholesale glob, so a change to CLI code would
have launched nothing; `docs-check` would also have run pointlessly on CLI-only
changes. Fix: both workflows scope to `tools/*.py` and `tools/tests/**`; decision
D52 records the deviation from the box's tools-tree wording. Status: closed at
this head; the CLI keeps its dotnet CI, the Python tooling gets docs-check.


## PR #89 - docs: the 02-working-contract epilogue; the initiative is landed

- Reviewed: 2026-11-30
- Head at review: `71b8f89` (single-commit PR; this entry's own record commit is
  `42eaee5`, the verdict-record pattern every PR here used)
- Base: `master` (includes merged #88)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md`

### Findings

None.

### Checked and clear

- The diff is exactly the two remaining plan-index conventions for a landed
  initiative: the phase-05 row moves from In progress to Landed (true since #88
  merged), and the epilogue paragraph lands under the row block, in the
  user's-perspective voice the conventions require. No other file touched.
- All five rows now read Landed, each backed by a merged PR (#80, #82, #84,
  #86, #88) with its qa verdict in this file; the overview's gap table was
  already filled; the index keeps the initiative's folders as the "why is this
  the way it is" record.
- The epilogue names the finished contract's surfaces accurately, including
  the D21 trim (four laws) and the phase-05 mechanical checks; it stays
  plan-facing prose, so the jargon exemption for internal files applies.
- `python tools/plan_check.py` prints `pass`; tools tests OK. The PR carries
  `Closes #78`, so the initiative's tracking issue closes on merge.


## PR #89 (final pass) - re-verify at `39fdba7` before merge

- Reviewed: 2026-11-30
- Head at review: `39fdba7` (the epilogue commit `71b8f89`, the verdict record, and
  the SHA correction; the working diff is the epilogue plus this file's entries)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/agents/qa.md`

Re-read in full at the merge candidate: the working diff is two files,
`plan/plan.md` (phase-05 row to Landed; the epilogue paragraph, its facts
re-checked against the merged phases - four laws per D21, the version stamp,
the fourth reviewer, the mechanical checks) and `REVIEWS.md` (this PR's own
verdict records, including the SHA correction). `plan_check.py` prints `pass`;
tools tests OK; the PR is MERGEABLE/CLEAN, not a draft, and carries `Closes #78`.
No new findings.


## PR #93 - start of the 03-preview6-release initiative

- Reviewed: 2026-11-30
- Head at review: `1b019c3` (findings raised against `cb3b820`, closed in `1b019c3`
  before the verdict; the working diff is unchanged - the fix is the commit message's
  `Refs:` footer)
- Base: `master`
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: plan-workspace docs only (`plan/03-preview6-release/overview.md`,
  `plan/03-preview6-release/phase-01-skill-contract-audit.md`, one `plan/plan.md` row);
  no `src/`, `tests/`, or `tools/` changes, so no test obligation attaches

### Findings (closed at `1b019c3`)

- **Low - commit footer convention.** The start commit (`cb3b820`) ended its body with
  `Issue: #92` instead of the `Refs: #92` footer AGENTS.md requires so
  `git log --grep '#92'` lists exactly the commits behind the box (precedent: the
  02-working-contract start commit `ea90a9f` ends `Refs: #78`). Closed by amending the
  message; the diff is untouched. Verified: `git log --grep '#92' --oneline` now lists
  the start commit.

### Checked and clear

- The diff implements exactly the agreed phase order (skill contract audit ->
  marketplace skills -> docs-ship -> release prep) with the overview's pinned metric
  (undocumented public members in packed output = 0, CI-enforced in the docs-ship
  phase) and caveats C1-C3; no unplanned scope, no code changes.
- `python tools/plan_check.py` prints `pass` on the head; the first attempt had failed
  it (ID ranges and index rows reserved for phases without docs) and was fixed in the
  files before the commit, matching the checker's range/doc agreement rule.
- Issue #92 was filed before the boxes naming it (created 2026-11-30, head pushed
  after); its title follows Conventional Commits and names no slice or phase
  (`docs(skills): verify every skill's API contract, behavior claims, and style
  against the code`); its acceptance criteria match the phase doc's Done list.
- The index row reads In progress for a phase that is starting, with its issue filed -
  not a ticked box or a premature Landed.
- Plan-start changelog precedent: the 02-working-contract start commit touched only
  `plan/` files and carried no changelog entry (`ea90a9f`); this PR matches.
- `Tracking: none` in the overview is a template-allowed shape (each phase's issue
  carries its work), consistent with the row/issue conventions.

The phase-01 boxes stay unticked: nothing but the initiative start has landed; the
audit itself is the next work on this branch.


## PR #94 - the skill contract audit (phase-01 of 03-preview6-release)

- Reviewed: 2026-11-30
- Head at review: `e869364`
- Base: `master`
- Verdict: **good**, mergeable - and the gate that completes the phase's last checkbox
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: the phase-01 contract (`.opencode` contract source:
  `plan/03-preview6-release/phase-01-skill-contract-audit.md`); docs-only - the playlists
  skill fix, both changelog entries, and the phase doc's claim table; no `src/` changes

### Findings

None at this head.

### Checked and clear

- The diff implements exactly the phase contract's three lenses and fix box; no unplanned
  scope. The claim table covers all 15 skills with file:line or test-name evidence per row.
- The fix's replacement API claims verified against `src/` at this head:
  `PlaylistJson.Serialize/Parse/TryParse` (`src/Duack/PlaylistJson.cs:39,20,24`),
  `MusicPlaylistController(PlaylistConfig, Random?)`
  (`src/Duack/MusicPlaylistController.cs:35`),
  `MusicManager(IMusicBackend, MusicPlaylistController, MusicConfig?, ...)`
  (`src/Duack/MusicManager.cs:148`); the "same format the CLI uses" claim rests on
  `PlaylistFile` delegating to `PlaylistJson` (AGENTS.md's hard rule).
- Changelog discipline: dated `#### 2026-11-30` subsection under Fixed, symptom + fix +
  evidence location, `(#92)` reference, no slice/phase names; skills-changelog line in the
  established format; C2 honored (stamps untouched at 0.1.0-preview.5).
- Boxes 1-4 ticked in the same commit as the work they describe (`e869364`), with D10/G10
  recorded in the same commit; `plan_check.py` prints `pass`.
- Docs-only scope: no library behavior change, no test obligation (C1).
- The review pass itself lands the completion commit: box 5 ticked, the pinned metric's
  landed line, and the plan index row to Landed, per the plan-phase PR gate.
## 2026-11-30 — api-reviewer audit of the public API surface (pre-release sweep)

- Reviewed: 2026-11-30, tree `c07b4a8` (findings re-verified as unchanged at `a1c42dd`:
  everything since is docs-only)
- Reviewer: the `api-reviewer` lens per `.opencode/agents/api-reviewer.md`, run over the
  surface the December preview ships (no open diff; the audit stands in for the review a
  public-surface diff would get)
- Verdict at that head: **blocked - XML doc completeness** (the doc contract is unenforced
  and unshipped on the packages the release publishes; nothing else failed)
- Disposition: findings 1 and 2 are phase-03 of `plan/03-preview6-release/` (docs-ship),
  finding 4 is its phase-04 (release prep); their issues are filed when each phase doc is
  written. Finding 3 is a `design/TODOS.md` one-off.

### Findings

1. **High - published packages ship no XML doc file.** No project sets
   `GenerateDocumentationFile` (checked every `src/**/*.csproj` plus
   `Directory.Build.props`), so `dotnet pack` emits no `.xml`: NuGet consumers get no
   IntelliSense, and the doc contract the docs-writer brief and this audit enforce is never
   compiler-checked (CS1573/CS1591 cannot fire). Verify: `dotnet pack src/Duack` - no
   `.xml` beside `Duack.dll`. Criterion: XML doc completeness on shipped surface.
2. **Medium - public members without the doc contract.** `MusicManager.IsPaused`
   (`src/Duack/MusicManager.cs:352`) and `MusicManager.Stop(float?)`
   (`src/Duack/MusicManager.cs:377`) - both ship in the unreleased pause/fade work, and
   every sibling readback on the type carries a doc; plus the adapter surfaces:
   `KniMediaPlayerHost` (class and members, `src/Duack.KNI/KniMediaPlayerHost.cs:8`),
   `WebPlayerSettingsStore` (`src/Duack/WebPlayerSettingsStore.cs:33,40,72,99`),
   `FilePlayerSettingsStore.Save/Clear` (`src/Duack/FilePlayerSettingsStore.cs:83,108`),
   `InMemoryPlayerSettingsStore` (`src/Duack/InMemoryPlayerSettingsStore.cs:10,24,40`),
   `SoundEffectAudioInstance` (`src/Duack.MonoGame/SoundEffectAudioInstance.cs:18-50`).
   The owning interfaces carry the contracts; IntelliSense does not flow to implementers
   without `<inheritdoc/>`. Criterion: XML doc completeness on new public members. A
   prior review (2026-11-28, docs-writer pass above) had already flagged the
   `<param>`/`<returns>` prose style as a pre-existing, repo-wide, separate-change matter;
   this finding is the missing-entirely subset.
3. **Low - AGENTS.md names a source-generated context that does not exist.** The hard
   rule's text lists `Duack.PlaylistJson`, `AudioLibraryManifestJson`, `PlayerSettingsJson`;
   the first two exist as public types, the third does not - the settings context is the
   internal `PlayerAudioSettingsJsonContext` (`src/Duack/PlayerAudioSettings.cs:73`). A
   reviewer verifying against the rule's own text fails. Criterion: audits check against
   AGENTS.md; the rule text must name real surface.
4. **Low - `KniMediaPlayerHost.TrySeek` reflection vs IL trimming**
   (`src/Duack.KNI/KniMediaPlayerHost.cs:91-118`). The reflection into KNI private fields is
   a documented, wrapped trade-off ("Revisit if KNI ships a managed seek"), but under IL
   trimming the probed private fields can be trimmed away: `TrySeek` then returns false
   forever while `SupportsSeek` (`src/Duack.KNI/MediaPlayerMusicBackend.cs:75`) still
   reports true - a consumer-visible lie on the trimmed web head. Criterion: AOT and
   source-generated constraints. Verify: publish the web head trimmed and exercise a seek.

### Checked and clear (at that head)

- AOT/source-gen in the core: all three serialization surfaces ride source-generated
  contexts (`PlaylistJson`, `AudioLibraryManifest.cs:69`,
  `PlayerAudioSettings.cs:73`); no hand-rolled JSON in a public path; no reflection in
  `src/Duack`; the KNI JS interop uses `[JSImport]` source generation.
- Breaking-change discipline: every recent breaking entry carries its "What breaks for
  consumers" paragraph as an independent revert unit, with `duack-skills/CHANGELOG.md` and
  `MIGRATION.md` coupled.
- Naming and overloads: `With*` authoring, `*Of`/`*For` readbacks, no second-name or
  reorder-only overloads found.
- The same-day follow-up audit of the skills' heaviest consumer
  (`Duack.Sample.Crossfade`, the sample behind the crossfade and playlists skills) found
  the sample-side regression recorded as issue #95 (fix up as PR #96); the skills-side
  finding (the playlists skill's removed-API example) is PR #94.


## PR #98 - the changelog user-impact contract (Keep a Changelog structure)

- Reviewed: 2026-11-30
- Head at review: `70affde` (the branch integrated master after #94 and #97 merged; the
  reviewed diff is against that base)
- Base: `master`
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: docs-only - `CHANGELOG.md` (structure + entry edits), `AGENTS.md` (the
  changelog-discipline rule), `docs/style-guide.md` (the "Changelog entries" contract),
  `.opencode/agents/docs-writer.md` (the review duty); no `src/`, `tests/`, or workflow
  changes

### Findings

None at this head.

### Checked and clear

- The diff is exactly the four intended files; no unplanned scope, no library behavior.
- Structure: Unreleased carries `### Fixed` / `### Changed` / `### Added` /
  `### Known Limitations` / `### Internal` directly under the heading, no `#### date`
  subheadings (13 remain, all in released sections, untouched per the history-preservation
  constraint). The one reclassification: the `audio-config.json` removal sits under
  `### Removed` in the preview.5 section, now stating who is affected - content preserved.
- Entry conservation through the restructure: the duplicate fresh-fade-in entries merged
  into one (core fix + the sample-wrapper follow-up, one `(#95)` reference); the six
  process entries moved to `### Internal` intact (nothing deleted - the
  inconsistent-changes rule holds); KNI spelled out at the reader's first meeting;
  the breaking entry links `duack-skills/MIGRATION.md`.
- Rule consistency: `AGENTS.md`'s rewritten discipline (three-question contract, KAC
  structure, `### Internal`, identify-by-PR/issue) matches the file's actual shape; the
  release-bookkeeping section's "promotes it into the tagged version's dated section"
  stays accurate (the version heading carries the tag-date). `release.yml` needs no change:
  its promotion matches the `## [Unreleased]` heading and passes the body through -
  verified against the script at `.github/workflows/release.yml:86-97`.
- `docs/style-guide.md` owns the voice (the three questions + rules); the `docs-writer`
  brief reviews against it and cites it - no rule restated twice.
- `python tools/plan_check.py` prints `pass`, including the jargon gate over the
  restructured changelog.


## PR #96 - the crossfade sample's fresh fade-in reads as Fading in, not Restarting

- Reviewed: 2026-11-30
- Head at review: `bd79a81` (the branch integrated master after #98 merged; the conform
  dropped the PR's own changelog entry - master's merged fresh-fade-in entry already tells
  the full story including the sample-wrapper fix, so the entry would have been the
  duplicate the changelog contract forbids)
- Base: `master`
- Verdict: **good**, mergeable - closes #95
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: the two-line `Game1.cs` fix only; the changelog/documentation side landed with #98

### Findings

None at this head.

### Checked and clear

- The fix: `Game1.TransitionFromTrack`/`TransitionToTrack` return the manager's nullable
  readbacks unchanged (`samples/Duack.Sample.Crossfade/Game1.cs:61-62`) - the coalescing
  with the never-null `CurrentTrackName` that dead-coded the razor's "Fading in"/dash
  branches is gone.
- All five razor consumers of the two properties handle null
  (`samples/Duack.Sample.Crossfade/Pages/Index.razor:60-64,86,91`); verified during the
  audit that only `Duack.Sample.Crossfade` carried the pattern (checked
  `Duack.Sample.Web`, `Duack.Sample.Desktop`).
- No test pins the sample UI - the written reason is already in master's changelog entry
  (the razor/`Game1` surface has no headless test surface; the manager contract is pinned
  by `Fresh_start_fade_in_has_no_from_track` on both backend shapes).
- `python tools/plan_check.py` prints `pass`.

## PR #101 - the marketplace skills pass (phase-02 of 03-preview6-release)

- Reviewed: 2026-11-30
- Head at review: `ae9d90c` (work commits `5a81464`, `4bc126c`; `3797a0e` merges
  master's #102/#103; `ae9d90c` is the changelog-convention fix this review forced)
- Base: `master` (`5537628`)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: the phase-02 contract
  (`plan/03-preview6-release/phase-02-marketplace-skills.md`); docs-only - install
  sections, availability lines, `metadata.packages` frontmatter across the 15 skills,
  the `skills.sh.json` discovery contract, the README one-liner, both changelogs, and
  the phase doc; no `src/` changes

### Findings

1. **Fixed at this head.** The skills-changelog line sat under a dated
   `## 2026-11-30` section while #103 (merged mid-phase) made the release workflow
   date the `## Unreleased` section at release time. Rule: the changelog discipline's
   current shape (main `CHANGELOG.md` contract, AGENTS.md). Proof: the pre-fix head's
   `duack-skills/CHANGELOG.md` dated the #100 line. Required fix, landed in
   `ae9d90c`: the line now heads the `## Unreleased` list with #102's entries.
   Status: fixed.

### Checked and clear

- The diff implements exactly the phase contract's five boxes; no unplanned scope
  (the `skills.sh.json` box was added to the phase doc in the same commit it shipped,
  per the discovered-work rule, with D21 recorded).
- Availability claims verified against `src/` at this head: web seek is real but
  duration reads zero (`src/Duack.KNI/MediaPlayerMusicBackend.cs:63,75`), the web
  settings store is `LocalStorageKeyValueStorage`
  (`src/Duack.KNI/LocalStorageKeyValueStorage.cs:7`), both SFX backends implement the
  positional seam (`src/Duack.MonoGame/SoundEffectSfxBackend.cs`,
  `src/Duack.KNI/WebAudioSfxBackend.cs`).
- The `skills.sh.json` custom-paths contract verified against the skills CLI source
  (`vercel-labs/skills`: `docs/creating-skills.md`, `src/skills-sh-config.ts`): entries
  start `./`, stay inside the repo, and the container walk depth covers
  `duack-skills/<name>/SKILL.md`. The frontmatter needs only `name` (all 15 already
  lowercase-hyphen) and `description`; `metadata.duack`/`metadata.packages` ride as
  inert YAML keys.
- Changelog discipline: one entry in the main changelog's `### Changed` with the
  who-notices/what-to-do shape, `(#100)` reference, no slice or phase names; C2
  honored (stamps untouched at 0.1.0-preview.5); skills line in the one-line-per-skill
  format.
- Docs-only scope: no library behavior change, no test obligation (C1), the no-test
  reason stated in the entry.
- Box ticks and the plan index row to Landed landed in the work commits on this PR
  branch (`Refs: #100` on each); `python tools/plan_check.py` prints `pass`.

## PR #105 - IntelliSense docs ship with the packages (phase-03 of 03-preview6-release)

- Reviewed: 2026-11-30
- Head at review: `dd03d24` line of work (`50c49e6` work, `b4dc078` YAML fix, the multi-TFM path fix);
  the review pass records the verdict
- Base: `master` (`a28e98b`)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: the phase-03 contract (`plan/03-preview6-release/phase-03-docs-ship.md`); build flags
  (`GenerateDocumentationFile` on the three shipped projects), the CI pack check, XML doc
  comments closing the api-reviewer audit's finding-2 list, the changelog entry, and the plan
  files

### Findings

None at this head. Two CI iterations were fixed in-pass on the branch (workflow-YAML quoting
in the step name; the multi-TFM `lib/<tfm>/` XML path) and are recorded as G30 with the
failing-first evidence on issue #104 — the check's first failure on a green package is the
red half of the red/green pair.

### Checked and clear

- The `src/` diff is XML doc comments and csproj build flags only — no signature, no
  behavior; `git diff origin/master...HEAD -- src/` filtered of `///` lines shows only the
  three `GenerateDocumentationFile` additions.
- The finding-2 list is closed exactly: `MusicManager.IsPaused`/`Stop(float?)` carry real
  prose in sibling style; `KniMediaPlayerHost` documents the class and inherits members from
  `IMediaPlayerHost` (which owns the contracts, verified in
  `src/Duack.KNI/IMediaPlayerHost.cs`); the stores inherit from `IPlayerSettingsStore`;
  `SoundEffectAudioInstance` inherits from `IAudioInstance`/`IPanningVoice`. No `<inheritdoc/>`
  points at an interface lacking the prose.
- Architecture: no package or project reference added anywhere; `src/Duack` stays pure BCL;
  the BCL-only empty-cache check still runs in CI and passed.
- CI is the C3 evidence: run `46506045951` (fail, honest red), run `46506591963` (pass,
  37s, ends "All three shipped packages carry a non-empty XML doc file") — recorded on the
  issue; `python tools/plan_check.py` prints `pass`.
- Changelog: `### Added` entry under `## [Unreleased]` with who-notices/what-to-do shape,
  `(#104)` reference, no slice/phase names, and the no-runtime-change plus
  failing-first-test reason stated.
- Boxes 1-3 ticked in the work commit, box 4 (evidence) ticked in this completion pass with
  the metric's landed line; index row moved to Landed, per the plan-phase PR gate.

## 2026-11-30 — api-reviewer surface audit (is the public surface too big?)

- Reviewed: 2026-11-30, tree `1122e48` (PR #105 branch; src identical to master plus
  doc comments)
- Reviewer: the `api-reviewer` lens per `.opencode/agents/api-reviewer.md`, run over the
  full public surface of the four shipped projects at the maintainer's request
- Verdict: **good** - the core's size is proportionate; the outliers are deliberate,
  documented, and none is a release blocker

### Surface census

| Project | Public member-lines | Files | Dominant contributors |
|---|---|---|---|
| src/Duack | 412 | 43 | `MusicManager` 39, `AudioConfig` 31, `DuckMixer` 24, `AudioLibrary` 22 |
| src/Duack.MonoGame | 24 | 4 | `SoundEffectAudioInstance` 10 |
| src/Duack.KNI | 71 | 7 | `MediaPlayerMusicBackend` 21, interop seams |
| tools/DuackCli | 170 | 8 | `LoudnessAliases` 110, `LoudnessAnalyzer` 39 |

### Findings

1. **Medium - the CLI loudness alias wall is a second-name surface.**
   `tools/DuackCli/LoudnessAliases.cs:4-221`: five facades (`LoudnessMeter`, `Loudness`,
   `TrackLoudnessAnalyzer`, `AudioLoudness`, `LoudnessComparer`), each ~22 public
   methods delegating 1:1 to the same-named `LoudnessAnalyzer` member - which itself
   carries ~13 in-type aliases (`LoudnessAnalyzer.cs:189` names them "Extra aliases
   for discoverability"). One operation (`Measure`) has up to seven public names.
   Criterion: naming consistency ("flag a second name for one concept").
   Mitigations: it is the tool package (consumers run `duackcli`, they do not
   reference the types), the intent is stated in the code, and no skill teaches these
   APIs. Not blocking. Disposition: registered as a decision item in
   `design/TODOS.md` (keep with a stated reason, or `[Obsolete]` the facades in a
   later preview - a preview break with its own entry).
2. **Low - a second record for one concept.** `LoudnessAnalyzer.cs:10-22`:
   `TrackLoudness` and `LoudnessMeasurement` are identical shapes bridged by implicit
   conversions both ways. Same criterion; mitigated by the conversions and the
   stated docs. Same disposition (fold into finding 1's decision).
3. **Low - stated aliases in the core sequencer.** `MusicTransitionSequencer.cs:67,85,101`
   (`IsFadingDown`, the FadeIn/FadeOut method aliases, each documented "Studio alias").
   Three members with a stated OBS-vocabulary reason. Accepted.
4. **Low - the transitional dual readback.** `IMusicBackend.cs:72` /
   `MusicManager.cs:193`: the legacy float `CurrentTrackElapsedSeconds` /
   `CurrentTrackDurationSeconds` coexists with the `TimeSpan` surface
   (`Position`/`Duration`). Documented as legacy in the track-duration skill; a
   deprecation candidate for a later preview, not a blocker (removal is a preview
   break needing its own entry).

### Checked and clear

- The core's 412 lines are proportionate: authored-config model objects
  (`AudioConfig`, `PlaylistConfig`, builders) are public data carriers by design
  (the preview is code-first), and the two real controllers (`MusicManager`,
  `DuckMixer`) are flat readback-plus-command surfaces consistent with the skills'
  teaching of them.
- The adapters are thin (24 / 71) - glue over seams, matching the "adapters are thin"
  rule in the adapters skill.
- No new second names appeared in the PR #105 diff (doc comments only); the
  findings above are pre-existing, surfaced now because the request asked for the
  whole picture.

## PR #108 - the CLI loudness alias wall removal (#106)

- Reviewed: 2026-11-30
- Head at review: `f4bf08f`; base `master` (`ca1e0c6`)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step,
  plus the api-reviewer lens (the diff is a public-surface removal)
- Scope: issue #106 only — the removal, its changelog/MIGRATION/skills entries, and the
  completed decision item leaving `design/TODOS.md`

### Findings

None at this head.

### Checked and clear

- The diff is pure removal plus the required records: 330 deletions, 29 insertions, and
  every insertion is a changelog, skills-changelog, MIGRATION, or TODO edit — no behavior
  change, no signature kept behind a new name.
- api-reviewer lens (breaking-change audit): the preview rule is honored — removed, not
  `[Obsolete]`-d; one `### Removed` entry with the "What breaks for consumers" paragraph
  (honest: zero production references; external alias callers do one rename per call
  site); own revert unit (the alias wall + entries are one atomic revert); matching
  `duack-skills/` update present (skills-changelog line; the cli skill's content needed
  none — it teaches the commands, stated in the entry); `MIGRATION.md` old-to-new pair
  present. Additive-first justification: the additive shape existed and was the problem
  (seven names for one operation); the surface audit and issue #106 record it.
- The canonical members the `duackcli` path uses (`Cli.cs:244-260`) are untouched;
  no reference to any removed symbol remains anywhere (`src/`, `samples/`, `tools/`,
  `tests/` — grep-verified after the removal).
- No-test reason stated in the changelog entry (the aliases delegated to members pinned
  by their own tests); CI green at this head (run `46517617705`: build, full headless
  suite including `Duack.Tools.Tests`, BCL-only check, XML-doc pack check — the CLI's
  `duackcli.xml` still ships, now without 110 redundant entries).
- `python tools/plan_check.py` prints `pass` (it also caught the stale TODO path before
  the commit — fixed by deleting the completed item, per that file's contract).

## PR #109 - the legacy float readback removal (#107)

- Reviewed: 2026-11-30
- Head at review: `61f300c`; base `master` (`407b4ad`)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step,
  plus the api-reviewer lens (an interface-surface removal)
- Scope: issue #107 only — the removal across the interface, manager, both backends, the
  sample's two dead view-model properties, the nine test fakes, the matching skill
  updates, and the changelog/MIGRATION/skills lines

### Findings

None at this head.

### Checked and clear

- The diff removes exactly the pair named in the issue; `Position`/`Duration`/
  `SupportsSeek`/`Seek` are untouched, and `MusicPositionTests` (which pins the
  `TimeSpan` surface) required no change — the right evidence that the surviving
  surface is the pinned one.
- api-reviewer lens: preview rule honored (removed, not `[Obsolete]`-d); one
  `### Removed` entry with the "What breaks for consumers" paragraph naming both
  affected consumers (interface implementers delete members; readers switch to
  `Position`/`Duration`); own revert unit; `MIGRATION.md` old-to-new pair;
  skills updated where the removed members were taught (track-duration description +
  legacy sentence, audio-core quick reference) with skills-changelog lines — the
  coupling rule's "matching duack-skills update" is real here, not just a line.
- The sample's two removed properties were dead (no consumer in the sample); the nine
  fakes lose boilerplate only (grep shows no test asserted the float pair's values).
- No-test reason stated in the changelog entry; CI green at this head
  (run `46519262980`: full headless suite, BCL-only check, XML-doc pack check —
  the doc files in the nupkgs shrink with the removed members).
- `python tools/plan_check.py` prints `pass`.
## PR #113 - the transition meter fix (#112)

- Reviewed: 2026-11-30
- Head at review: final head (CSS fix `2e20d34` line + the `TransitionClockTests` commits)
- Verdict: **good**, mergeable
- Reviewer: orchestrator session following `.opencode/commands/pr-review.md`'s qa step
- Scope: issue #112 — the sample CSS fix and the headless clock pins; no library change

### Findings

None at the final head. The TDD loop is recorded honestly: the first red was the test's own
expectation (the completing frame flips `IsTransitioning`, so the last live meter sample is
one frame short of full duration — 0.9833 = 1.0 - 1/60), the second red was a test-authoring
error (the fresh fade-in is itself a live transition, so a warmup cannot assume zero live
frames), and the third was a compile fix (xUnit's `Assert.EndsWith` is string-only). After
each, the pin was corrected, not the core: the clock was already monotonic, frame-bounded,
and boundary-continuous — which is the assertion the issue needed, since the reported
stutter was presentation-side.

### Checked and clear

- The behavior report: the reporter verified the CSS fix in Firefox ("the stuttering is
  gone"), recorded here and on the issue.
- `TransitionClockTests` (three tests): fresh fade-in and sequenced crossfade clocks are
  monotonic and frame-bounded across the phase boundary; the meter ratio (`clamp(elapsed /
  duration)`, the sample's exact expression) never goes backwards and reaches within one
  frame of the end; an ended transition stays ended.
- CI green at the final head (run `46525703090`); the core `src/` diff is empty — sample CSS
  and tests only; `plan_check.py` prints `pass`.
- The changelog entry's no-test reason was replaced by the tests' story when the tests
  landed in the same PR.
## PR #120 - the preview.6 release prep (#119, #114)

- Reviewed: 2026-11-30 (second pass)
- Head at review: `595e2da` (release-prep commits + the master merge) with the QA
  fix commit on top
- Verdict: **good**, mergeable (CI confirmation pending on the QA-fix head; the
  28 stdlib tool tests and `plan_check.py` pass locally)
- Reviewer: orchestrator session following `.opencode/agents/qa.md`
- Scope: phase-04 of `03-preview6-release` — the C2 stamp refresh, the
  skill-frontmatter validator gate, and the #114 XML-doc drift fix; no library
  behavior change

### Findings (both fixed in this PR)

- **Blocking: the new `check_skill_frontmatter` crashed on the test
  convention it must support.** The check called `d.relative_to(ROOT)`, but the
  existing tests (and any reuse) call the checks with a root other than the
  process cwd — every failing-skill scenario raised `ValueError` instead of
  recording a problem. Found by writing the check's tests (red), fixed with the
  same `try/except ValueError` fallback `check_slice_rows` already uses (green).
- **High: the check shipped with no tests** — the only `plan_check.py` behavior
  in the diff without a pin, against AGENTS.md's test-first rule. Four tests
  added (`tools/tests/test_plan_check.py`): absent-validator skip, valid skill
  clean, invalid skill flagged with its path and the validator's last output
  line, and empty validator output still flagged with `exit 1`.

### Checked and clear

- All six #114 sites: every disambiguated cref names a real overload
  (`Play(string)` on `MusicPlaylistController`, `Advance(float)` on the
  sequencer, `SetMute(string, bool)` on `BusMixer`); the cross-assembly and
  const-doc sites are plain text. No remaining invalid or overload-ambiguous
  cref pattern in `src/` (grepped). Zero-XML-doc-warnings evidence comes from
  the CI build log (C3).
- The 15 skills' frontmatter validates clean with the reference validator
  (0.1.1); the stamp/version-note claims now name 0.1.0-preview.6 consistently;
  `MIGRATION.md`'s last-shipped anchor deliberately stays at preview.5 until
  the tag lands.
- Changelog entries match the style contract (effect-first headline, who
  notices, what to do; coupling entries in both changelogs; no slice or phase
  names).
- The merged changelog keeps both sides' entries (#117, #121 from master; #114,
  #119 from this branch).
- Architecture: `plan_check.py` gained stdlib imports only; `src/Duack` gained
  doc-comment edits only — no package or project reference moved.
- `python tools/plan_check.py` prints `pass`; `python -m unittest discover
  -s tools/tests` runs 28 tests, all green.
## PR #125 - the MusicManager.Play doc block (#123)

- Reviewed: 2026-12-01
- Head at review: `5a21528`, CI run `46544620376` green
- Verdict: **good**, mergeable
- The build log at this head carries **no CS1571** — the duplicate-param site is gone; one
  coherent summary, one param per parameter. The remaining warnings in its log are the #120 and
  #126 classes (this PR branched off master before those merge); they clear as those PRs land.

## PR #126 - the clock fake's TrackEnded raiser (#124)

- Reviewed: 2026-12-01
- Head at review: `a28ba85`, CI run `46544949218` green
- Verdict: **good**, mergeable
- The build log at this head carries **no CS0067** — the raiser matches the `MusicManagerTests`
  precedent (sets `IsTrackPlaying = false`, invokes the event). Same note: the log's remaining
  warnings belong to the #120 class and clear when that PR lands.
## The skills.sh pack copy — docs-writer review

- Reviewed: 2026-12-01, against `.opencode/agents/docs-writer.md`'s contract
- Copy under review: the pack form values recorded as D41 in
  `plan/03-preview6-release/phase-04-release-prep.md`
- Verdict: **good**, with one claim-backed fix landed in the same pass

### Findings

- **High: "re-checked mechanically on each change" claimed more than the mechanism
  did.** The brief's rule is to never document what the code does not do, and the
  validator gate is skipped-when-absent — `docs-check.yml` never installed the
  validator, so the gate always skipped in CI and the claim was false. Fixed by
  adding the install step (the overview's recorded alternative shape), so the
  gate runs on every docs-path change and the copy's claim is true. The #119
  changelog entry absorbs the workflow change (one story, one entry).
- The version claim says the exact stamp version (0.1.0-preview.6), matching the
  skills' `metadata.duack` — the qa lens had already required this; a bare
  "verified against Duack preview" would be unverifiable.
- KNI carries its first-use expansion ("KNI (web)"), per the style contract.
- No marketing tone; topic chunks named six, within Miller's Law; no planning
  jargon.
