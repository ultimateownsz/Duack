# Phase 03: the dungeon's audio layer

- Problem: the dungeon's loop now holds attention — the game-feel core,
  the wave economy, and the separated pack give it pressure worth
  listening to — but it runs silent, and silence is the sample's own
  topic unowned: voice limits and cue variation appear nowhere in it,
  and #171's gameplay-driven mix states still have no gameplay surface
  (the story demos' rides are scripted, not driven by a fight).
- Shape: the dungeon's own audio content under per-sample ownership;
  kill cues through the marble bag under the global voice cap with the
  on-screen active-voice counter (the reverted #275/#281 scope re-lands,
  nearly as-is from squash commits `e4ba9f8`/`f43e37b` — the no-asset
  glyph renderer is already dead code in the head, waiting to be wired);
  gameplay-driven combat/calm mix states with the next wave's spawns
  interrupting the calm fade mid-transition (#171); the upgrade menu's
  audible choices (#173) with config hot-updated at runtime.

  The #336 mix-state design, agreed ahead of the work (2026-12-30): the
  dungeon's driver is named `MixStateSetup` — the story sample's
  `MixStateController` name is not carried over (the maintainer's
  ruling; D30). State names author through the enum adapter pattern the
  mix-states skill prescribes (`DungeonMix { Calm, Combat }`, mechanical
  `Name()`, both-direction startup sync check), not raw strings (D31).
  Combat reads the wave pressure: at least the authored enemy count
  inside an authored pressure radius, or one chaser point-blank; the
  calm fade begins only when the field thins past the release threshold
  — the two thresholds give the hysteresis, and a driver that holds the
  last state in between never flaps. The calm fade's duration is
  authored long enough that the respawn trickle (one per the respawn
  delay, crossing the pressure radius in the chasers' closing time)
  interrupts it mid-fade — the library restarts the ease from the
  current factors, so no snap. The heads wire the real managers over an
  empty-or-scanned library (desktop scan guarded for the missing audio
  root; web manifest likewise) and surface the transition readback in
  the HUD, so #336's state machine is verifiable while playtesting
  before any audio file lands. When this work lands, the mix-states
  skill's enum example moves from the abstract `GameMix` sketch to the
  dungeon's real adapter, and its runnable-example lines name the
  dungeon beside the story demos (D31's obligation).
- Caveats: C1, C2, C4, C8, C9.
- Ordering note: the maintainer re-ordered on 2026-12-30 — this phase
  starts before phase-02's LDtk rooms box (#287, stays open there) and
  before the play verdict lands. #171's acceptance was written against
  rooms ("combat while any enemy lives, calm on the room's last kill");
  on the wave field the same case falls out of the wave structure —
  combat while the pack presses, calm when it thins, the next wave's
  fresh spawns interrupting the calm fade mid-transition. When this
  phase's boxes get their issues, #171's text needs that adaptation
  noted.
- Done: the dungeon plays its own audio on both heads — kill cues
  through the bag under the voice cap with the counter visible,
  combat/calm riding the wave pressure with an audible mid-fade
  interruption, and every shop card an audible change — pinned
  headlessly where the logic allows, with the maintainer's listening
  notes filed as issue evidence.

## Context

- Do not load: other phases' plan files, superseded history, or the
  landed initiatives — this doc plus `../overview.md` is the contract;
  pulling in more drags stale state into the work.
- Check: `python tools/plan_check.py` printing `pass`, the `qa` verdict
  on each PR diff, the headless pins green in CI, and human listening
  on both heads (no agent listens: the interruption moment, the cap's
  steal behavior, and the bag's no-repeat rule are listened verdicts) —
  evidence as comments on the boxes' issues, never in this file.

## Pinned metric

Before: 0 of 5 portfolio samples (phase-02's record; the count moves
only on the maintainer's fun verdict, which has not landed — the
verdict box stays open on phase-02). Target for this phase: the
dungeon audio-complete on both heads with headless pins for the
accounting logic (voice ledger, bag draws, state transitions) — the
features exist whether or not the verdict has landed. Record the
actual effect here when the phase lands, including regressions on the
way.

## Work

The checkbox list is the phase's truth. It is non-exhaustive: work
discovered mid-phase becomes a new box or a new phase, never quiet
widening of the ones that exist. Every tick lands in the same commit
as the work it describes.

Each box carries its issue number, created before the work starts:
`- [ ] <step> (#N)`. The issue title follows Conventional Commits
(`type(scope): <what it ships>`), never the phase name; the issue
holds the problem, acceptance criteria and repro; this file holds
status. End every implementing commit with a `Refs: #N` footer so
`git log --grep '#N'` gives the exact set to review, document, or
revert. Review verdicts and listening results go in issue comments as
evidence, never as status.

- [ ] the dungeon's audio content: its own cue and track files under
  per-sample ownership, the `duackcli scan` manifest, the CI audio
  gates green, and the run-boundary crossfades per D35 (issue
  pending — created just before this box starts; the grenade's throw
  cue and the lob's drawn visual land here too per D37)
- [x] the mix-state change is visible on screen: a screen-edge
  vignette whose alpha rides the transition ease (warm on combat,
  cool on calm) and the `Describe()` readback colored by state, on
  both heads — D33 (#343)
- [x] the grenade upgrade: a cooldown-gated throw whose AoE burst
  kills a pack at once — the voice cap's on-demand showcase moment,
  riding the existing upgrade, shake, and particle systems — D34
  (#345)
- [x] kill cues through the marble bag and the global voice cap, with
  the on-screen active-voice counter on both heads — the #275/#281
  salvage re-lands (#349)
- [x] gameplay-driven combat/calm mix states riding the wave pressure,
  the next wave's spawns interrupting the calm fade mid-transition —
  #171 adapted from rooms to the wave field (#336)
- [x] the dungeon sample gains both web heads per the exp 17 ruling:
  the KNI/Blazor head renamed .Web → .KNI (naming ruling), a new
  MonoGame.Web .Web head modeled on the crossfade sample's landed
  shape (presentation ruling; the adapter is the real
  `src/Duack.MonoGame.Web` package), CI and README lines following
  (#338)
- [ ] the grenade's throw targets the pack: the chaser nearest the
  player at throw time, the facing only as the empty-field fallback,
  the arrival clamped into the map bounds so no lob detonates off-map
  — D39 (#357)
- [ ] the grenade reads in play: the run's first shop offers it first
  (every later shop keeps the random pool), and the lob draws bigger
  and flashes on approach (#358)
- [ ] the grenade grows through the shop: a three-level card whose
  blast radius widens per level (60/85/110), the ring and the burst at
  the owner's level's radius — D40 (#361)
- [ ] the upgrade menu's audible choices: each shop card an audible
  change on one owned topic, config hot-updated at runtime — #173
  (issue pending)
- [x] the HUD keeps only what a player reads: the developer-only
  `Describe()` readback line and the state-tint pass on it retire from
  all three heads, the driver's method and counters with them — the
  icon and the vignette carry the state signal (#371)

## Shipped notes

One line per ticked box, written in the same commit as the tick;
changelog voice or `internal (#N)` - see `_templates/phase.md`.

- gameplay-driven combat/calm mix states on both dungeon heads: the `MixStateSetup`
  driver reads the wave pressure every frame (hysteresis on the enter/release
  thresholds, a point-blank survivor holding combat), the next wave's respawns
  interrupt the calm fade mid-transition, both HUDs read the transition back, and
  the mix-states skill's enum example rides the real `DungeonMix` adapter (#336)
- the mix-state change visible on screen: a screen-edge vignette whose alpha rides
  the transition ease (warm on combat, cool on calm), stepped bands falling off
  inward, and the `Describe()` readback in the settled state's tint (#343)
- both web heads per the exp 17 ruling: the KNI/Blazor head renamed
  `Duack.Sample.Dungeon.KNI` (folder, csproj, namespaces, slnx, CI paths; behavior
  unchanged) and a MonoGame.Web `.Web` head added over the real `Duack.MonoGame.Web`
  adapter - the guarded manifest read, the managers over the element music host and
  WebAudio, `MixStateSetup` ticked every frame, the Describe readback in the HUD;
  silent until audio content lands (#338)
- the grenade upgrade: a one-level shop card whose buy arms an automatic, cooldown-gated
  lob that throws itself on the authored cadence from the player's facing and kills every
  chaser inside the arrival point's blast radius at once, riding the existing kill juice,
  camera shake, and particles (#345)
- kill cues through the marble bag under the global voice cap: every kill (bullet, dash, or
  the grenade burst, which draws its pack's worth at once) draws from the authored
  `hit-1`/`hit-2`/`hit-3` bag with no immediate repeat, the drawn cues ride the frame to the
  heads' `SfxManager`s over the `WithVoiceLimit(8, 3s, Oldest)` config, and the heads' HUDs read the
  VOICES count plus one slot bar per cap voice off the existing BMFont path; headless pins
  cover two full bag cycles, 12 s of held fire reaching the cap without passing it and
  draining to zero, and the burst's multi-cue draw through the capped manager — all audible
  no-ops until the audio-content box lands the files (#349)
- the HUD keeps only what a player reads: the developer-only `Describe()` readback line and
  its state-tint pass retire from all three heads with the driver's method and press
  counters — the state-colored icon carries the state identity and the vignette the change;
  the line's pin moved to the readback properties it meant, no new pin for a removal (#371)

## Decisions and gotchas

Stable IDs from the range reserved for this phase in
`../overview.md`, assigned in first-come order. The ID lands in both
files in the same commit as the work the decision describes.

- D30: the dungeon's mix-state driver is `MixStateSetup`; the story
  sample's `MixStateController` name is story-side and not carried over
  (maintainer ruling, 2026-12-30, before #336's work).
- D31: state names author through the mix-states skill's enum adapter
  pattern (`DungeonMix`, both-direction startup sync); when #336 lands,
  the skill's enum example moves from the abstract `GameMix` sketch to
  the dungeon's real adapter and its runnable-example lines name the
  dungeon beside the story demos.
- D32: the release condition requires the pack thinned past
  `MixCalmReleaseCount` AND no chaser point-blank; a point-blank
  survivor holds combat on its own (#171's consumer description;
  maintainer ruling, 2026-12-30). The thinning-release pin stages its
  survivors inside the pressure radius but outside the point-blank
  radius, so "thinned" reads the count, not point-blank presence.
- D33: the mix-state change signals on screen through a screen-edge
  vignette whose alpha rides the transition ease (warm on combat,
  cool on calm) plus the `Describe()` readback colored by state; the
  chip-with-progress-bar alternative was rejected as less game-feel
  (maintainer ruling, 2026-12-31). Amended 2027-01-01 (#371): the
  readback half retires — the icon (D38) carries the state identity
  and the vignette the change; the HUD keeps only what a player reads.
- D34: the voice cap's showcase moment is the grenade shop upgrade —
  a cooldown-gated throw whose AoE burst kills a pack at once, firing
  the bag's cues simultaneously on demand; the barrel-prop and
  no-mechanic alternatives were rejected (maintainer ruling,
  2026-12-31).
- D35: the dungeon's track-level crossfades live at the run
  boundaries (menu → gameplay → run-over) over one looping gameplay
  track; the mix states keep easing the buses unchanged (the #171
  design); per-state combat/calm themes are parked in the deferred
  register with the listening-session reopen condition (maintainer
  ruling, 2026-12-31).
- D36: the grenade's throw is automatic — owning the card is the
  demand, the cooldown the only gate; no dedicated input is mapped and
  `DungeonInput` stays untouched, amending the issue's original input
  contract (maintainer ruling, 2026-12-31).
- D37: the in-flight lob's drawn visual folds into the audio-content
  box together with its throw cue — the cue needs the same launch
  readback, and no contract line demands a drawn projectile
  (maintainer ruling, 2026-12-31). Amended 2026-12-31 (#351): the
  drawn lob landed there, ahead of the audio box — the automatic
  throw read as dead in play with an invisible lob — while the throw
  cue still waits for the audio-content box.
- D38: the mix-state signal is a state-colored icon replacing the
  band — placed in the screen's bottom-right corner and sized to stay
  noticed by the maintainer's capture review, which moved it from the
  first top-right placement under the stats stack and set its colors
  apart from the health/enemy palette; the icon carries the state's
  name in its own color so the mapping is learnable in play (the
  style guide's Paradox of the Active User); the band alternative was
  rejected by the maintainer's playtest (#351; maintainer rulings,
  2026-12-31).
- D39: the grenade's throw targets the pack, not the walk — at throw
  time the lob flies to the enemy nearest the player (the pack the
  kiting loop runs from, which the landed throw flew away from: the
  blast burst ahead of a kiting runner, on empty ground), the last
  facing only as the empty-field fallback, and the arrival point clamps
  into the map bounds so no lob ever detonates off-map; the flight
  keeps its authored airtime (the per-throw speed is the distance the
  lob must cover, so the #354 arrival readback stays exact), and the
  throw stays automatic and input-free (D36 holds). This supersedes the
  fixed-distance-along-facing shape D34's ruling landed; the card, the
  cadence, and the burst are unchanged (#357; maintainer playtest,
  2026-12-31).
- D40: the grenade's blast radius grows through the shop levels — a
  three-level card (level 1 starts meaningfully smaller than the
  one-size 110 D34's ruling landed: 60/85/110, authored per level in
  the tuning, retunable after a playtest), the burst and the #354 ring
  resolving at the owner's current level's radius; the ring hangs off
  the readback's committed radius (the sim-owned-geometry pattern of
  ArrivalX/ArrivalY), so it can never drift from the burst. The shop
  re-offers the card while below max and the first shop still leads
  with it (level 1); targeting (D39) and the automatic input-free
  throw (D36) are unchanged. This supersedes D34's one-level shape;
  the targeting and the cadence are unchanged (#361; maintainer
  playtest, 2026-12-31).
