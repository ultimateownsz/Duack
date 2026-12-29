# Duack Sample — Dungeon (desktop)

The portfolio's game-feel-first dungeon sample: a top-down crawler whose point is how it
*feels* — walk acceleration/deceleration, a cooldown-gated dash with i-frames, a camera
with lookahead + lerp follow + decayed screen shake, hit-stop on kills, squash & stretch
poses, and particle trails and bursts — all on placeholder rectangles, all pinned
headlessly in `tests/Duack.Sample.Dungeon.Tests` (#286). The deepnight GameFeelDemo is the
technique reference.

The game runs **silent** by design: the audio layer (mix states, voice limits, cue
variation) is a later phase, built on a game the maintainer has called fun. The web head
already starts from the press-anywhere gesture that browsers require before audio can
play (#175, #177), so nothing here precludes that layer.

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
Skin — bought with 1/2/3 or A/B/X. On the third hit the run ends with a summary; the next
run (Enter or Start) resets the world but keeps every upgrade you chose, so each short
run builds on the last.

## Layout

- `../Duack.Sample.Dungeon` — the engine-free game-feel core (pure BCL): the controller,
  camera rig, and every authored constant in `DungeonTuning`.
- This project — the MonoGame DesktopGL head: input translation (keyboard + gamepad) and
  placeholder-rectangle rendering. No audio wiring yet.
