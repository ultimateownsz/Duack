# 07-sample-portfolio: audio-led dungeon game samples on both heads

- Problem: the library's shipped features (crossfade quality, ducking,
  voice limits, buses, player settings) are proven by focused tech demos
  and headless tests, but a developer deciding to migrate hand-rolled
  audio code has no runnable *game* where the features appear because
  gameplay needs them - and the button-only demos give the GitHub Pages
  surface nothing playable for ducking, voice stealing, bus routing, or
  persisted settings (#156).
- Tracking: #156 — the initiative-level issue. Each phase checkbox names
  its own issue number, written on the box before work starts; see
  `_templates/phase.md`.
- Pinned metric: portfolio samples (the crossfade vignette, the settings
  Breakout, the stealth room, the world-swap puzzle, the hoarde arena)
  building on both heads with headless gameplay pins in their engine-free
  cores: 0 of 5 before, 5 of 5 after; enforced by the sample test projects
  the CI build runs.

The portfolio: each sample owns one topic and leads its README with it.
The vignette refactors the existing crossfade demo into a branching story
where a choice crossfades the theme (the A/B duration and hard-cut
controls stay). The Breakout sample owns player settings and buses - the
mix-state showcase is deliberately not here, it rides the story demos
under the mix-state initiative. The stealth room owns ducking (alert
cues duck the music), spatial panned footsteps, and an ambience bus
faded by region. The world-swap puzzle owns crossfade-as-mechanic (one
map, stone/water and brimstone/lava variants, swap crossfades the
themes). The dungeon sample (working name; the portfolio's fifth slot,
formerly the hoarde arena) owns voice limits and cue variation (a
visible active-voice counter, kill cues through the bag) and replaces
the button-only concurrency sample, which is removed in its own
change - but only once the game is fun (maintainer redirect
2026-12-21, #282 superseded): the wave-shooter cut was reverted
because an audio showcase wearing a gameplay skin is not a game, so
this sample is built game-feel-first (the deepnight GameFeelDemo's
techniques on LDtk rooms, Dead Cells hybrid pacing) with Duack's
audio layered on a fun game. #171's consumer request widens its
scope once: the rooms' encounters drive the two named mix states,
combat while any enemy lives and a calm transition on the room's
last kill, with the next room's fight interrupting the calm fade
mid-transition (#171) - the gameplay-driven mix-state case the
scripted story demos cannot show, and the only sample whose gameplay
produces the interruption naturally. Maintainer decision (2026-12-27, planning session): once #171's fight cycle lands and the story keepers have migrated - per-context scales, the sfx duck pulse, the state HUD line, the both-heads shared-config dogfooding - the dungeon game retires the story demos and becomes the sole mix-state showcase; the retirement is its own recorded change following C7's salvage-before-delete discipline, as the concurrency sample's replacement already is. An upgrade menu at a points threshold makes
the tweaks replayable: three choices, each an audible change on one
owned topic - rapid fire pressures the voice cap, rich kills add a
second cue family to the bag, war drums deepen the combat state and
shorten the calm fade (#173) - with the menu itself incidental and
every effect authored config hot-updated at runtime, and selecting
an upgrade is itself the audible demonstration - the burst at the new
rate, one cue from the new family, combat re-entered at its deepened
factors - so the change is its own confirmation (#173).

The samples share one bus vocabulary so their READMEs repeat the same
snippet instead of five variants: `WithBus("ambience", ...)` for world
audio and `WithBus("ui", ...)` for interface cues; a play routed to
`ambience` is world audio, one routed to `ui` is interface, and an
un-routed cue lands on `sfx` - a sample-portfolio convention that lives
in the READMEs, never in the skills (C5, C6 bound what it may claim).

## ID ranges

Decisions are `D<n>`, gotchas `G<n>`, stable across the initiative.
Blocks of ten are reserved per phase; assign in first-come order within
the block. Phases cite other phases' IDs; nothing is renumbered or
reused.

- phase-01: D10 to D19, G10 to G19
- phase-02: D20 to D29, G20 to G29
- phase-03: D30 to D39, G30 to G39

## Cross-cutting caveats

Stated once here, numbered C1, C2, and so on, and cited by every phase
they affect. Three phase docs restating the same caveat guarantee three
drift-apart copies.

- C7: a sample is deleted only after its replacement is ready and tested,
  and the deletion first salvages code the portfolio still needs - the
  concurrency sample's no-asset pixel-glyph HUD (digit and button
  drawing, voice-slot bars) is the placeholder-mode renderer the other
  samples borrow, so it moves out before that project goes.
- C8: every game is playable via keyboard or game controller on both
  heads (desktop and web) - each head's input path covers both devices
  per adapter, and the README names the controls.
- C9: the audio-unlock UX is part of input support, not an afterthought:
  Chromium does not count gamepad input as a user-activation gesture, so a
  web run started from a pad needs exactly one click or keypress before
  audio is audible (Firefox resumes from the pad alone). Every web sample
  ships the shared host's first-gesture resume plus the on-screen amber
  hint (#175, #177) and lets a pad press start the game, so the flow is
  press-anywhere-to-play: input works immediately, the hint disappears on
  the first real gesture, and the audible showcase - the thing the sample
  exists to sell - is never silently muted behind browser policy (evidence
  on #160, #162).
- C1: the sandbox has no .NET SDK, so build/test/red-green evidence
  comes from CI; the web heads build explicitly where the solution
  build cannot carry them.
- C2: committed art is CC0 only (Debts in the Depths, credited in each
  sample README even though CC0 does not require it); packs with a
  no-redistribution license (Tiny Swords) are optional downloads behind a
  README pointer, never committed; every sample runs and passes CI as
  placeholder rectangles with no third-party assets present.
- C3: dungeon-themed audio (SFX and tracks) is authored by the
  maintainer under the two-directory convention; until it lands, samples
  reuse the existing sample cues - agents author no audio.
- C4: perceptual verdicts (does the duck feel right, does the crossfade
  sound right) are human listening, recorded as evidence comments on the
  owning issue; numeric ones (duck ratio readback, voice counts,
  transition seconds) are agent-verifiable.
- C5: every sample duck is music-targeted (`duck: true`) - a
  bus-targeted duck is the buses skill's unvalidated case (no real
  project has used one), so wiring one would need a listening gate plus
  matching skill and skills-changelog lines; none is planned.
- C6: persisted player settings are the master/music/sfx pair only -
  the settings store deliberately carries no per-bus volumes, so
  ambience/ui sliders are runtime `BusMixer` writes, and a menu's wording
  must not promise persistence the API does not have.

## Gaps (filled when the initiative lands)

Anything this initiative deliberately does not do, with the stated
reason. A stated reason ends the question; an unexplained gap invites
the question forever.

| Gap | Reason |
|---|---|
| FlatRedBall 1/2 desktop variants of the samples | sequenced after the both-heads portfolio lands; cores are written engine-free so the variants stay ports, not rewrites |
| The mix-state showcase in the settings sample | owned by the mix-state initiative riding the story demos (#127); the maintainer's non-interactive ruling scoped button-driven state demos out of the story demos, so this sample stops at player settings and buses |
| A radio-stations sample and a day/night sample | superseded by the vignette and world-swap designs, which need the same feature space for a mechanical reason |
| A sprite/animation manifest | rejected in design (D10): the game names its animation files directly, so a runtime index would duplicate the project file; the audio manifest stays audio-only because cue enumeration there is a runtime concern |
