# Duack style contract

How Duack speaks to consumers: the API surface, the skills, the docs,
the error messages, and the runtime behavior. Every entry is a law of
UX, a one-line Duack rule that implements it, and the citation.

`AGENTS.md` already implements several laws mechanically (its changelog
discipline and checkbox rules cover the Zeigarnik, Occam, Parkinson, and
cognitive-bias equivalents; the working-contract initiative states
them), and some laws are owned by other rules outright (Postel's Law by
`qa`'s security section, Jakob's Law by the vocabulary rule in
`AGENTS.md`, the Peak-End Rule by the transition-correctness tests).
This guide covers only what no rule owns; the full mapping, including
the owned laws and where each lives, is `design/ux-law-mapping.md`.

## Skills and docs

- **Paradox of the Active User** — people act first and read later, if
  at all. Duack rule: every skill and README section leads with a
  copyable example, then the explanation; never a paragraph of theory
  before the first line of code.
  Citation: https://lawsofux.com/paradox-of-the-active-user/
- **Cognitive load / chunking** — information is easier to process in
  meaningful groups. Duack rule: each skill owns one topic; a change
  that needs two skills' worth of explanation is two changes.
  Citation: https://lawsofux.com/millers-law/
- **Miller's Law** — people hold about 7 (plus or minus 2) items in
  working memory. Duack rule: a sample or quick-start wiring keeps to
  about seven named steps; anything longer gets split into stages the
  reader can finish one at a time.
  Citation: https://lawsofux.com/millers-law/

## Error messages

- **Von Restorff Effect** — the thing that differs from the rest is
  the thing that gets noticed. Duack rule: one exception says one
  problem and names the offending value; it never carries a second,
  quieter message the caller will miss.
  Citation: https://lawsofux.com/von-restorff-effect/

## Add-on trigger

A new law joins this guide only when a real incident maps to it: a
consumer report, a failed review finding, or a support question whose
root cause the law names. The adoption is recorded as an ADR naming
the incident. A law added on speculation is a law nobody enforces.
