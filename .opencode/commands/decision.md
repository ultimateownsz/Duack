---
description: Author a decision record with structure - problem, options with evidence, recommendation, and the right filing place in the plan workspace
---

Author a decision for $ARGUMENTS.

1. Restate the problem in one paragraph, in the consumer's terms.
2. Pre-classify it before any debate, per the reality-tester pattern
   adopted from FlatRedBall2's Engine Debate Committee: answer
   "would perfect documentation prevent this failure, or is the API
   the problem?" — missing information, API design flaw, or incorrect
   existing docs. Documentation does not fix footguns; it makes an
   AI step on them confidently. An API design flaw goes to
   `api-reviewer`, not to a doc entry.
3. Apply the auto-approve pre-filter: an unambiguous placement (a
   gotcha added to the skill that already owns the topic, a typo, an
   agreed default applied as written) routes straight to the owning
   surface without a decision record. Only contested items get the
   full treatment below.
4. Enumerate the options with code and test evidence — what each
   option changes in the code, what a test pins under each, never
   prose against prose.
5. Pick a recommendation and file it in exactly one place: a new gate
   or cross-cutting caveat in the initiative's `overview.md` when it
   binds future phases; a `D<n>`/`G<n>` line in the active phase doc
   when it is a phase-level decision or gotcha; a
   `design/deferred.md` entry when it is a parked idea with a
   reopening condition.
6. Cite by the plan conventions: relative links to the plan files and
   the issue number as the cross-artifact key; never a forge URL, and
   never a slice or phase name as an identifier.

Any agent may bring the idea; the `docs-writer`'s naming and UX-law
proposals are the expected common case, since it holds the consumer's
mental model — but the decision record is written against the code and
its tests, never against the prose.
