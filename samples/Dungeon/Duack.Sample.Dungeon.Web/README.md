# Duack Sample — Dungeon (web)

The KNI/Blazor WASM head of the dungeon sample: the same engine-free game-feel core as
the desktop head — walk + dash, camera lookahead/lerp/shake, hit-stop, squash & stretch,
particles — rendered as placeholder rectangles (#286). The game runs **silent** by
design; the audio layer is a later phase.

## Run

Requires the .NET 10 SDK with the WASM build tools:

```
dotnet run --project samples/Dungeon/Duack.Sample.Dungeon.Web -c Release
```

Then open the launched URL and press anywhere to play. (The web head is deliberately not
a solution member; CI builds it by name.)

## Controls

| Action            | Keyboard               | Gamepad               |
| ----------------- | ---------------------- | --------------------- |
| Move              | WASD / arrows          | Left stick / D-pad    |
| Aim the gun       | Mouse                  | Right stick           |
| Fire              | Left click / Space / J | A / Right trigger     |
| Dash (upgrade)    | Left Shift / K         | B / Left trigger      |
| Pick upgrade      | 1 / 2 / 3              | A / B / X             |
| Next run          | Enter                  | Start                 |

Press anywhere on the boot screen to start — the gesture is the browser's audio unlock
the later audio layer starts audible behind (#175, #177). Chromium does not count a
gamepad button as user activation, so the first click or keypress is the one that counts.

## Head wiring

- KNI's platform input factory is registered explicitly so `Keyboard.GetState` and
  `GamePad.GetState` reach the browser (#160), with the synthetic `gamepadconnected`
  re-dispatch workaround for pads present at boot.
- The host ticks the game from `requestAnimationFrame` with a variable time step, so the
  dash cooldown and every authored duration stay wall-clock accurate at any rAF rate.
