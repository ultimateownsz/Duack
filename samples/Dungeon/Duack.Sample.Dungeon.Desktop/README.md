# Duack Sample — Dungeon (desktop)

The portfolio's game-feel-first dungeon sample: a top-down crawler whose point is how it
*feels* — walk acceleration/deceleration, a cooldown-gated dash with i-frames, a camera
with lookahead + lerp follow + decayed screen shake, hit-stop on kills, squash & stretch
poses, and particle trails and bursts — all on placeholder rectangles, all pinned
headlessly in `tests/Duack.Sample.Dungeon.Tests` (#286). The deepnight GameFeelDemo is the
technique reference.

The audio layer's **gameplay-driven mix states** are wired (#336) — a case distinct from the
story demos' scripted rides: the story sample's mix follows an authored script, while the
dungeon's driver reads the wave pressure around the player every frame (combat while the pack
presses, calm once it thins, the calm fade interrupted mid-fade by the next wave's respawns).
The motivation is a reddit request relayed in #171: "the last enemy from wave one keeps the
fight mix going; when it dies, the mix starts fading," and a new wave starting halfway into
that fade must come back from its current volume — no snap, no restart from zero.
While the states ride the audio config, the change itself reads on screen: a compact state-colored
icon in the screen's bottom-right corner warms as combat engages and cools back on the release,
its color easing with the transition, an interrupted fade continuing from the color on screen —
and the state's name (COMBAT / CALM, the target's name mid-fade) rides beside the square in the
icon's own color, so the color's meaning is learnable in play (#351). The game
still runs **silent** until audio content lands (the maintainer authors audio; no audio files
ship with the sample), but the state machine is real and readable in the HUD while
playtesting. The web head plays the same states over the KNI platform `MediaPlayer` and
WebAudio today; when content lands it moves to the MonoGame.Web adapter, the crossfade
example's pattern. The web head already starts from the press-anywhere gesture that
browsers require before audio can play (#175, #177), so nothing here precludes that layer.

## Voice limits and cue variation

This sample is the portfolio's voice-limit and cue-variation showcase, and the README leads
with it because it is the point. Hold fire under wave pressure: the on-screen **VOICES**
row — the active/cap ratio (e.g. `0/8`) beside its own square gauge, one row above the
mix-state icon in the screen's bottom-right corner on the existing BMFont HUD, the gauge
filling with the voice pressure (empty at 0/8, full at the cap) — never passes the cap of
8, and the slot bars above the row (filled = live voices, empty = free headroom) appear
only while the limiter is under pressure — a burst or a pile-up of kills — lingering a
beat after it eases. The
limiter steals the oldest voice rather than
dropping a cue silently, and the counter's accounting is pinned headlessly: the fight's real
pressure (cooldown-gated volleys plus the grenade's pack burst, each voice alive for its
authored 3 s) demands far more than 8 overlapping voices, and `SfxManager.ActiveVoiceCount`
reaches the cap and never exceeds it. After the pressure stops, the authored lifetimes age
every voice out, the bars drain, and the row hides after its beat (#349, #353).

Every kill — bullet, dash, or the grenade's burst — draws its cue from an authored marble
bag (`hit-1` / `hit-2` / `hit-3`, no back-to-back repeats; a burst draws its pack's worth at
once), so consecutive kills never sound the same even under an identical shot cadence. The
bag's composition is authored config in `DungeonAudio` (`DungeonAudio.KillCues`), and the
draws are pinned headlessly: two full cycles cover every authored cue exactly twice, never
repeating the previous draw. Until the audio-content box lands the files, every draw is a
missing clip — an audible no-op.

The dungeon follows the portfolio's shared bus vocabulary, the same snippet every sample
README repeats:

```csharp
var config = new AudioConfigBuilder()
    .WithBus("ambience", 0.8f)   // world audio: region loops, weather
    .WithBus("ui", 0.9f)         // interface cues: menus, clicks
    .Build();
// A play routed to "ambience" is world audio, one routed to "ui" is interface;
// an un-routed play — every kill cue in this dungeon — lands on sfx.
```

The voice cap rides the same authored config
(`DungeonAudio.BuildConfig()` → `config.Sfx.VoiceLimits`, global cap 8, oldest-voice
stealing), which the head passes to `SfxManager` and ages with `SfxManager.Update` on
unscaled time.

## Run

```
dotnet run --project samples/Dungeon/Duack.Sample.Dungeon.Desktop
```

## Controls

| Action            | Keyboard                    | Gamepad                     |
| ----------------- | --------------------------- | --------------------------- |
| Move              | WASD / arrows               | Left stick / D-pad          |
| Aim the gun       | Mouse                       | Right stick                 |
| Fire              | Left click / Space / J      | A / Right trigger           |
| Dash (upgrade)    | Left Shift / K              | B / Left trigger            |
| Pick upgrade      | 1 / 2 / 3                   | A / B / X                   |
| Next run          | Enter                       | Start                       |
| Quit              | Esc                         | —                           |

The starting kit is the gun: hold fire and steer shots with the mouse (the deepnight
GameFeelDemo's shooting feel — shot kick, muzzle sparks, hit-stop on kills). Chasers take
two bullets; dash through them instead and they drop at once. The wave strip across the
top fills toward the wave's kill quota — a notch at its 100%-of-quota edge marks the goal,
and the fill's color ramps toward gold across the last stretch before it (#354). Kills
award points; at an
authored threshold the world pauses and offers three upgrades — Swift Boots, Rapid Fire,
Twin Shot, Heavy Rounds, the Dash unlock itself, Deep Lungs (once dash is owned), Iron
Skin, and the Grenade — bought with 1/2/3 or A/B/X. The run's first shop always offers
the Grenade first — the first upgrade the player can make (#358) — and later shops draw
the pool at random, re-offering the Grenade while it sits below its three-level max (the
blast widening path, #361). The Grenade has no control row: it lobs itself whenever its cooldown allows, flying at the
chaser nearest the player — the pack the kiting loop runs from, the last facing only as
the empty-field fallback, the arrival clamped inside the map (#357) — the lob visible as
a bigger quad in flight that flashes as it closes on its arrival (#358), a faint ring at
the blast radius — the owner's level's radius, 60/85/110 through the shop levels
(#361) — marking the burst's reach around its arrival point (#351, #354) — and
its blast kills every chaser
inside the arrival point's radius at once (#345). On the third hit the run ends with a
summary led by its headline — the score in the mix-state icon's combat magenta at 3x,
kills/time/waves at 2x beneath it (#354); the next run (Enter or Start) resets the world
but keeps every upgrade you
chose, so each short run builds on the last.

## Layout

- `../Duack.Sample.Dungeon` — the engine-free game-feel core (pure BCL): the controller,
  camera rig, and every authored constant in `DungeonTuning`.
- This project — the MonoGame DesktopGL head: input translation (keyboard + gamepad) and
  placeholder-rectangle rendering, plus the audio wiring: a guarded library scan (no audio
  content exists yet, so it falls back to the empty library), the real `MusicManager` /
  `SfxManager` over the `SoundEffectClipLibrary`, and the `MixStateSetup` driver easing
  the mix between calm and combat.
