Phase 05: workspace-hygiene

- Problem: the plan workspace's state files drifted from reality —
  `design/TODOS.md` keeps items that landed (its own rule says done
  items are deleted), `design/deferred.md` still carries its template
  instruction line ("entries below are examples") from the workspace
  kit install long after the entries became real, and slice index
  rows lag landed checkboxes (REVIEWS.md 2026-11-22 caught Slice C
  ticked while its README row read "in progress"); nothing mechanical
  checks the tick/index/landed agreement, so the drift recurs.
- Shape: a one-time hygiene pass over `design/` and the
  `docs/plans/vnext/README.md` rows, plus mechanical checks in
  `tools/plan_check.py` so the classes of drift fail the check instead
  of waiting for a reviewer to notice: a slice whose boxes are all
  ticked must not read "in progress", `TODOS.md` items whose condition
  landed get flagged, and the `deferred.md` template instruction is
  gone. The ICM-architect restructure pattern is the reference method:
  audit, classify, migrate, validate with the walk test. Two more
  ICM-architect template patterns are adopted here by citation: the
  "Do NOT load" anti-context clause and the "Check as one concrete
  act" line (both from its stage-CONTEXT template) upgrade
  `plan/_templates/phase.md`, and its keep-out word-list mechanism
  becomes a jargon check over consumer-facing docs.
- Caveats: C1, C3, C4, C5.
- Done: `design/deferred.md` header describes the register, not the
  template; `design/TODOS.md` holds only genuinely-open one-offs
  (verified per item against git history, with the verification
  recorded); every `docs/plans/vnext/README.md` slice row matches its
  slice tick state at audit time, with the audit recorded here;
  `tools/plan_check.py` fails on slice-row/tick drift; the tools tests
  (`python -m unittest discover -s tools/tests`) cover the new check;
  `plan/_templates/phase.md` carries the "Do not load" and "Check"
  lines; the provenance section of `AGENTS.md` cites the two
  ICM-architect template adoptions; a `docs-check` CI workflow runs
  the workspace checks on docs-path changes and `ci.yml` ignores the
  `tools/` tree; `plan_check.py` passes.

## Pinned metric

Before: `plan_check.py` checks statuses, links, ID ranges, and template
shape but not tick/index agreement; known drift instances: 1 recorded
(REVIEWS.md, Slice C), plus the stale `TODOS.md` lines and the template
header in `design/deferred.md`. Target for this phase: the three stale
instances gone; a new `plan_check.py` check (slice-row vs tick state)
exists with a regression test that fails without it. Record the audit
findings and the check's failure-count on the current tree here when
the phase lands.

## Work

The checkbox list is the phase's truth. Each box carries its issue
number, created before the work starts: `- [ ] <step> (#N)`.

- [ ] One-time `design/` hygiene: delete the "entries below are
  examples... replace them with the real backlog" sentence from
  `design/deferred.md` (template residue from the workspace kit
  install; the entries have been real since the same-day register
  rewrite); audit `design/TODOS.md` line by line against
  `git log --grep '#<issue>'` and delete every item whose condition
  landed, recording the verification for each deleted line. (#N)
- [ ] One-time index audit: walk every `docs/plans/vnext/README.md`
  slice row against its slice's tick state and landing evidence,
  correct the mismatched rows with dates (the Slice C pattern:
  ticked boxes, "in progress" row), and record the audit here. (#N)
- [ ] Add the slice-row/tick drift check to `tools/plan_check.py`,
  test-first per C4: a red test with a fixture slice whose boxes are
  all ticked while its row reads "in progress", then the green check;
  a fail line names the slice and both surfaces. (#N)
- [ ] Add the `design/TODOS.md` staleness check to `tools/plan_check.py`
  (a done-deleted register: items naming an issue whose plan box is
  ticked, or whose referenced PR landed, are flagged), test-first; or,
  if the check proves too heuristic at execution time, record the
  decision (D50 range) that `TODOS.md` hygiene stays a manual rule
  stated in the file header. (#N)
- [ ] Upgrade `plan/_templates/phase.md` with the two adopted
  ICM-architect stage-CONTEXT patterns (cited, per the standing
  provenance rule): a "Do not load" line per phase doc (what an
  eager agent would wrongly pull in — other phases' plan files,
  superseded slices' history, the whole `docs/plans/vnext/` tree) and
  a "Check" line naming the phase's checking act concretely (`qa`
  verdict, `plan_check.py`, human listening — and where the verdict
  record lands: `REVIEWS.md`); one line in `AGENTS.md`'s provenance
  section cites both adoptions. (#N)
- [ ] Add the consumer-facing jargon check to `tools/` (the
  ICM-architect keep-out mechanism, adopted by citation): a whole-word
  forbidden list (`slice`, `phase`, slice-letter identifiers, `Scene`)
  scanned over `CHANGELOG.md`, `duack-skills/`, `README.md` and issue
  titles where derivable, failing on a hit — the planning-jargon and
  naming bans `AGENTS.md` already state in prose become mechanical;
  test-first per C4. (#N)
- [ ] Add the `docs-check` CI workflow: triggered on the docs paths
  (all Markdown files, plus the `docs/`, `plan/`, `design/`,
  `duack-skills/`, `.opencode/` and `tools/` trees, mirroring
  `ci.yml`'s existing paths-ignore list plus the two additions),
  running `python tools/plan_check.py`, `python -m unittest discover
  -s tools/tests`, and the phase-05 jargon check — Python-only,
  seconds to run; code changes keep the dotnet CI, docs and plan
  changes get their own check, nothing runs where nothing changed.
  Add the `tools/` tree to `ci.yml`'s paths-ignore so Python-only
  tool changes stop launching the dotnet runner. Verify both routes:
  a docs-only PR skips CI and runs docs-check; a code PR still runs
  CI. (#N)
- [ ] Record the pinned-metric audit results in this doc and tick the
  boxes in the same commit as the work. (#N)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order.

- (none yet)
