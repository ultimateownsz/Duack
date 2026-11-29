Phase 04: opencode-enforcement

- Problem: `qa` reviews diffs against rules but not public API surface
  on its merits (naming consistency, overload count, AOT/source-gen
  constraints, XML doc completeness); decisions are authored by hand
  with no repeatable structure; and the small but real untrusted-input
  surface (playlist/manifest/settings JSON, CLI file handling) has no
  reviewer checklist.
- Shape: a fourth read-only subagent `api-reviewer` (edit-denied, the
  `qa` pattern) reviews any diff that touches `public` surface in
  `src/Duack` or the adapters — breaking-change audit against the
  phase-02 rule, naming/overload consistency with the existing builder
  surface, AOT/source-generated constraints (the web head), XML doc
  completeness on new public members, skills-changelog coupling
  (phase-03), and where a new API accepts input that outlives the
  caller's trust; a `/decision` command routes decision authoring
  into the existing plan workspace (a new gate in SHARED.md, an ADR
  deviation in the slice's STATUS.md, or a deferred entry); `qa`'s
  brief gains a security section; briefs stay plain Markdown so
  contributors' non-OpenCode tools can read them.
- Caveats: C1, C3, C4, C5.
- Done: `.opencode/agents/api-reviewer.md` and
  `.opencode/commands/decision.md` exist with edit-denied or command
  scope; `qa`'s brief carries the security section; `AGENTS.md`'s
  agent list covers four subagents; `plan_check.py` passes; no brief
  restates an `AGENTS.md` rule (C1).

## Pinned metric

Before: 3 subagents, 1 command; 0 security checklist items in `qa`;
public-API review is rule compliance only. Target for this phase:
4 subagents, 2 commands; `qa` security section present with the
trust-boundary rule (Postel) and the untrusted-JSON and CLI-path
checks; `api-reviewer` launched on at least one real public-API diff
with a recorded verdict. Record the counts and the verdict link here
when the phase lands.

## Work

The checkbox list is the phase's truth. Each box carries its issue
number, created before the work starts: `- [ ] <step> (#N)`.

- [ ] Write `.opencode/agents/api-reviewer.md`: read-only, edit-denied
  like `qa`; checks: additive-first/breaking-change audit (the
  phase-02 rule), naming and overload consistency against the existing
  builder surface, AOT/source-generated constraints, XML doc
  completeness on new public members, matching skills-changelog line
  (phase-03), trust-boundary flagging for input that outlives the
  caller's trust (file paths, spans, JSON). (#N)
- [ ] Write `.opencode/commands/decision.md`: restate the problem,
  enumerate options with code/test evidence, pick a recommendation,
  file it in the right place (SHARED.md gate, slice STATUS.md ADR
  deviation, or `design/deferred.md`); a command, not an agent — there
  is nothing to review, only structure to impose. Any agent may bring
  the idea — the `docs-writer`'s naming and UX-law proposals are the
  expected common case, since it holds the consumer's mental model —
  but the decision record is written against the code and its tests,
  never against the prose. Two patterns adopted by citation from
  FlatRedBall2's Engine Debate Committee (per the provenance rule):
  (a) the reality-tester's root-cause classification — every
  docs/naming proposal must first answer "would perfect documentation
  prevent this failure, or is the API the problem?" (missing
  information vs. API design flaw vs. incorrect existing docs),
  because documentation does not fix footguns, it makes the AI step on
  them confidently; (b) the auto-approve pre-filter — unambiguous
  placements (a gotcha added to the skill that already owns the
  topic) route straight to the owning surface without a decision
  record; only contested items get the full debate. Evidence and decision
  citations follow C5: relative links to the plan files, the issue
  number as the key, no forge URLs. (#N)
- [ ] Add the security section to `.opencode/agents/qa.md`: untrusted
  JSON deserialization bounds (collection growth from crafted
  playlists, depth/property-count sanity), no path traversal in CLI
  file arguments, stream disposal on malformed input, and the Postel
  trust-boundary wording (liberal within a format version, strict at
  the boundary) cited from `docs/style-guide.md` per C1. (#N)
- [ ] Update the agent list in `AGENTS.md` to cover the fourth
  subagent and second command, with their launch conditions, without
  restating their briefs. (#N)
- [ ] Record the pinned-metric counts and the first recorded
  `api-reviewer` verdict link in this doc; tick the boxes in the same
  commit as the work. (#N)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in ../overview.md,
assigned in first-come order.

- (none yet)
