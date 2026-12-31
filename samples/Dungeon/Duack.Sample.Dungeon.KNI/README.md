# Duack Sample — Dungeon (KNI web)

The KNI/Blazor WASM head of the dungeon sample: the same engine-free game-feel core as
the desktop head — walk + dash, camera lookahead/lerp/shake, hit-stop, squash & stretch,
particles — rendered as placeholder rectangles (#286). The audio layer's **gameplay-driven
mix states** are wired over the KNI platform `MediaPlayer` and WebAudio (#336), the same
case the desktop head plays; the game still runs **silent** until audio content lands —
no audio content ships with the sample, web heads cannot enumerate directories, and no
manifest exists to read, so the guarded manifest read falls back to the empty library.
When audio content lands it ships as the checked-in manifest plus files, and both web
heads read it (the crossfade example's pattern).
While the states ride the audio config, the change itself reads on screen: a mix-state vignette tints the screen edge warm as combat engages and cools back on the release, its alpha easing with the transition (#343).
The shop's Grenade upgrade rides the same core (#345): bought once, it lobs itself whenever
its cooldown allows — no control row, there is no input for it — and its blast kills every
chaser inside the arrival point's radius at once, riding the existing kill juice,
shake, and particles.

## Run

Requires the .NET 10 SDK with the WASM build tools:

```
dotnet run --project samples/Dungeon/Duack.Sample.Dungeon.KNI -c Release
```

Then open the launched URL and press anywhere to play. (Both web heads are solution
members, following the crossfade precedent; CI also builds this head by name.)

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
- The audio layer (#336): the real `MusicManager` / `SfxManager` over the KNI backends
  (`MediaPlayerMusicBackend`, `WebAudioSfxBackend`), driven by the same `MixStateSetup`
  the desktop head runs; its readback line is drawn in the HUD bottom left, so the state
  machine stays verifiable while playtesting before any audio file exists.
