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
While the states ride the audio config, the change itself reads on screen: a mix-state vignette tints the screen edge warm as combat engages and cools back on the release, its alpha easing with the transition (#343). The game
still runs **silent** until audio content lands (the maintainer authors audio; no audio files
ship with the sample), but the state machine is real and readable in the HUD while
playtesting. The web head plays the same states over the KNI platform `MediaPlayer` and
WebAudio today; when content lands it moves to the MonoGame.Web adapter, the crossfade
example's pattern. The web head already starts from the press-anywhere gesture that
browsers require before audio can play (#175, #177), so nothing here precludes that layer.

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
two bullets; dash through them instead and they drop at once. Kills award points; at an
authored threshold the world pauses and offers three upgrades — Swift Boots, Rapid Fire,
Twin Shot, Heavy Rounds, the Dash unlock itself, Deep Lungs (once dash is owned), Iron
Skin, and the Grenade — bought with 1/2/3 or A/B/X. The Grenade has no control row: once
bought it lobs itself whenever its cooldown allows, and its blast kills every chaser
inside the arrival point's radius at once (#345). On the third hit the run ends with a
summary; the next run (Enter or Start) resets the world but keeps every upgrade you
chose, so each short run builds on the last.

## Layout

- `../Duack.Sample.Dungeon` — the engine-free game-feel core (pure BCL): the controller,
  camera rig, and every authored constant in `DungeonTuning`.
- This project — the MonoGame DesktopGL head: input translation (keyboard + gamepad) and
  placeholder-rectangle rendering, plus the audio wiring: a guarded library scan (no audio
  content exists yet, so it falls back to the empty library), the real `MusicManager` /
  `SfxManager` over the `SoundEffectClipLibrary`, and the `MixStateSetup` driver whose
  readback line the HUD draws.
