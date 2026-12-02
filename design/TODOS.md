# Small one-offs

Items too small for a plan initiative (a doc fix, a sample tweak, a
rename) that are not being done this minute. One line each. Done items
are deleted, not ticked: this is not a plan lane, and there is no state
to keep. If an item grows, it leaves this file for plan/ (it needs
phases) or design/deferred.md (it is a parked feature idea).

- Acceptance-check the agent-plugin install commands in `duack-skills/README.md` on the
  real agents once (#131's packaging): run `claude plugin install duack@duack-skills`, the
  Cursor marketplace add, `codex plugin marketplace add ultimateownsz/Duack`, and
  `agy plugin install https://github.com/ultimateownsz/Duack` on a scratch project. The
  manifests are shaped after obsidian-skills and the published specs, and the skills.sh
  discovery is verified live (`skills use ultimateownsz/Duack@ducking` resolves), but no
  real plugin installer has consumed the manifests yet — the README's per-agent commands
  are unverified claims until one does.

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

