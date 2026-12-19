# UX-law mapping (backlog)

The full lawsofux.com catalog mapped to Duack use cases. This is a
backlog note, not a guide: an entry joins `.opencode/style-guide.md` only
per the guide's add-on trigger — a real incident that maps to the
law, recorded as an ADR naming the incident. Seven starter laws are in
the guide; the rest wait here so the mapping work is not redone.

| Law | lawsofux.com slug | Duack use case it would own |
|---|---|---|
| Jakob's Law | jakobs-law | Owned by the vocabulary rule in `AGENTS.md`: OBS-style audio terms, builder methods reading like configuration. Not in the guide. |
| Postel's Law | postels-law | Owned by `qa`'s security section (liberal within a format version, strict at the trust boundary). Not in the guide. |
| Peak-End Rule | peak-end-rule | Owned by the transition-correctness tests (a crossfade lands on its target volume, a transition on its target state). Not in the guide. |
| Doherty Threshold | doherty-threshold | A per-frame audio update that exceeds the threshold is a mix-drop bug, not a slow feature. |
| Goal-Gradient Effect | goal-gradient-effect | A long-running transition could report progress so consumers can drive UI toward completion; no incident yet. |
| Hick's Law | hicks-law | Builder method counts per task: a discoverability question, not a correctness one; no incident yet. |
| Fitts's Law | fitts-law | Sample wiring code: not applicable to a library API; recorded to close the mapping. |
| Aesthetic-Usability Effect | aesthetic-usability-effect | README and skills formatting polish; keep out until a readability incident is reported. |
| Serial Position Effect | serial-position-effect | Skill ordering: the first and last sections of a skill are what a hurried consumer reads; candidate for the next adoption. |
| Zeigarnik Effect | zeigarnik-effect | Already owned by `AGENTS.md`'s checkbox discipline (unfinished boxes stay visible); no guide entry needed. |
| Tesler's Law | teslers-law | Complex routing (per-bus effects) stays out of the core; owned by the architectural rules in `AGENTS.md`. |
| Pareto Principle | pareto-principle | Skill depth: the top builder path covers most consumers; the long tail goes to the changelog, not every skill. |
| Parkinson's Law | parkinsons-law | Already owned by the plan workspace's one-sitting phase rule; no guide entry needed. |
| Occam's Razor | occams-razor | Already owned by the architectural rules (pure BCL core, arithmetic buses); no guide entry needed. |
| Cognitive Bias (set) | cognitive-bias | Already owned by the `qa` brief's trust-nothing review posture; no guide entry needed. |
| Serial-position-adjacent (recency in code samples) | — | Folded into the serial position entry above. |
| Flow | flow | Runtime: a `MusicManager` update that stalls the game loop breaks flow; covered by the hot-path review items in `qa`'s brief. |
| Mere-Exposure Effect | mere-exposure-effect | API stability during preview: preview consumers tolerate familiar names longer; feeds the preview-breaking rule in `AGENTS.md`. |
| Banner Blindness | banner-blindness | Long `[Experimental]` caveats go unread; candidate if one is ignored in the wild. |
| Color, contrast and visibility set | color | Not applicable: a library has no visual surface. Recorded to close the mapping. |
| Remaining catalog pages | — | Selective attention, picture-superiority, and the rest of the 2024 second-edition additions map on demand per the add-on trigger; they are recorded here only when an incident names them. |
