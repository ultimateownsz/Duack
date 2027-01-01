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

- The #355 gauge cluster's drift-proofing one-liners (qa follow-ups, value-identical):
  `VoicesLabelScale = MixIconLabelScale` and `VoicesGaugeBottomOffset` as const arithmetic off
  `MixIconBottomOffset + MixIconSize + 6f` in `DungeonTuning` — the rows cannot drift until
  these land. Verdict proof on PR #355's verdict comment.

- Dungeon gameplay ideas parked at the audio re-order (2026-12-30): a kill-streak
  score multiplier and elite drops (guaranteed coin burst or a heart) - the streak's
  payoff is audio-shaped, so it revisits with the audio phase's kill-cue bag; and the
  single gated-variant probe (one fast, 1-HP sprinter from wave 4) to test whether a
  threshold enemy forces a shop answer - runs when the playtest returns to gameplay
  difficulty, after the audio layer lands.


- The war-drums tune (#173's unlanded third): a card or a one-off that deepens the combat mix's
  factors (or shortens the calm fade) so the #171-style interruption grows more dramatic under
  player choice — refiled here when #173 closed stale: the arena vehicle is gone, rapid fire and
  rich kills landed on the dungeon (#296, #349), and the interruption itself is #337's wave
  pressure. Tuning only, no core work; a playtest verdict decides the values.

- Kill-attribution juice (the press counters' successor, parked 2027-01-01): the per-kill-type
  screenshake/hit-stop/particle differentiation is already partial (blast kills freeze, dash kills
  crunch) — a tuning pass makes kill types FELT, not read; if kill types ever score differently,
  the readable form is a world-space popup at the kill site, never HUD chrome (states get icons,
  events get places).
