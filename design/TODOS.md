# Small one-offs

Items too small for a plan initiative (a doc fix, a sample tweak, a
rename) that are not being done this minute. One line each. Done items
are deleted, not ticked: this is not a plan lane, and there is no state
to keep. If an item grows, it leaves this file for plan/ (it needs
phases) or design/deferred.md (it is a parked feature idea).

- Fix the hard-rule text in `AGENTS.md` that names the source-generated settings context:
  it lists `PlayerSettingsJson`, which does not exist - the actual context is the internal
  `PlayerAudioSettingsJsonContext` (`src/Duack/PlayerAudioSettings.cs:73`). One-line docs
  fix plus its changelog line; found by the 2026-11-30 api-reviewer audit
  (record preserved in git history, formerly `docs/plans/vnext/REVIEWS.md`).
  File the issue when picking it up.

- A sweep that removes public API must cover every compiled extension, not just `.cs` and
  `.md`: the #107 removal missed `.razor` (`Index.razor` kept calling the removed member,
  #115) and CI was blind to it because the web samples were not in `Duack.slnx`. They are
  now; if a Blazor-workload gap shows up in CI, the workload install becomes part of CI.
  Check any future removal against all sample extensions (`.razor` included).

- When the hoarder sample replaces the concurrency example, it ships with a
  web csproj and its own `audio-manifest.json` alongside the desktop head -
  the per-sample layout (phase-02, #249) makes that one project inside
  `samples/<name>/`, not a restructure. The concurrency sample being
  desktop-only is fine until then (maintainer ruling, #249 review).

- Dungeon gameplay ideas parked at the audio re-order (2026-12-30): a kill-streak
  score multiplier and elite drops (guaranteed coin burst or a heart) - the streak's
  payoff is audio-shaped, so it revisits with the audio phase's kill-cue bag; and the
  single gated-variant probe (one fast, 1-HP sprinter from wave 4) to test whether a
  threshold enemy forces a shop answer - runs when the playtest returns to gameplay
  difficulty, after the audio layer lands.

- The #343 mix-state vignette reads too loud in the maintainer's playtest: a tuning
  pass over its authored constants in `DungeonTuning` — alpha first
  (`VignetteCombatAlpha` 0.55 → ~0.30, `VignetteCalmAlpha` 0.1 → ~0.05), band
  thickness/steps (`VignetteBandThickness` 28, `VignetteBandSteps` 3) only if alpha
  alone is not enough. The pins read the constants, so a constants-only pass stays
  green. Screenshot the tuned look from the headless `.KNI` capture and present both
  shots to the maintainer: **their approval gates the merge** - the PR sits open
  (ready, unmerged) until they approve the pictures or send new numbers. Runs right
  after the #345 grenade PR merges - both touch `DungeonTuning`, and implementers
  are serial. Baseline (pre-tuning, alpha 0.55) captured 2026-12-31 in the
  orchestrator scratchpad: `research/kni-vignette-before-*.png`.
