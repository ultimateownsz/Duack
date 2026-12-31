# Duack Sample — Dungeon (MonoGame.Web)

The MonoGame.Web head of the dungeon sample (the exp 17 presentation ruling: both web
heads per sample): the same engine-free game-feel core as the desktop head — walk + dash,
camera lookahead/lerp/shake, hit-stop, squash & stretch, particles — rendered as placeholder
rectangles (#286) over the first-party MonoGame.Web platform (browser-wasm + WebGL2, no
Blazor bootstrap) and the real `Duack.MonoGame.Web` adapter package. The audio layer's
**gameplay-driven mix states** ride the adapter's music bridge and WebAudio sfx (#336), the
same case the other two heads play; the game runs **silent** until audio content lands — no
audio content ships with the sample, web heads cannot enumerate directories, and no manifest
exists to read, so the guarded manifest read falls back to the empty library. When audio
content lands it ships as the checked-in manifest plus files, and both web heads read it
(the crossfade example's pattern).
While the states ride the audio config, the change itself reads on screen: a mix-state vignette tints the screen edge warm as combat engages and cools back on the release, its alpha easing with the transition (#343).
The shop's Grenade upgrade rides the same core (#345): bought once, it lobs itself whenever
its cooldown allows — no control row, there is no input for it — and its blast kills every
chaser inside the arrival point's radius at once, riding the existing kill juice, shake,
and particles.

## Run

Requires the .NET 10 SDK with the wasm-tools workload (`dotnet workload install
wasm-tools`): the browser-wasm runtime links SDL2 and the game's natives through
Emscripten, which `dotnet publish` proves end to end.

```
dotnet publish samples/Dungeon/Duack.Sample.Dungeon.Web/Duack.Sample.Dungeon.Web.csproj -c Release
```

Then serve the **publish output** (not the project folder) with any static file server and
open it in a browser:

```
python -m http.server 8080 --directory samples/Dungeon/Duack.Sample.Dungeon.Web/bin/Release/net10.0/publish/wwwroot
```

The boot gate pre-checks the adapter's JS bridge before starting: serving a stale or
partial folder puts the cause on the status line instead of a cryptic runtime error.

## Controls

| Action            | Keyboard               | Gamepad               |
| ----------------- | ---------------------- | --------------------- |
| Move              | WASD / arrows          | Left stick / D-pad    |
| Aim the gun       | Mouse (M toggles)      | Right stick           |
| Fire              | Left click / Space / J | A / Right trigger     |
| Dash (upgrade)    | Left Shift / K         | B / Left trigger      |
| Pick upgrade      | 1 / 2 / 3              | Stick / D-pad + A     |
| Next run          | Enter                  | Start                 |
| Quit              | Esc                    | —                     |

Manual aiming is off by default — the gun auto-aims and auto-fires; M (or pad Y) hands the
aim to the mouse cursor, and the right stick overrides either way while pushed. Gamepad
input rides MonoGame.Web's SDL2 stack (no KNI input-factory workaround here); the page's
boot gate starts from any pad button the same way the KNI head's does.

## Boot and audio unlock

Click Start or press any gamepad button on the boot screen. Chromium does not count a
gamepad button as a user-activation gesture, so a run started from the pad needs one click
or keypress before audio is audible — the `duack-music.js` bridge's wantPlaying retry makes
the first track audible mid-position then. The page is boot + status only (the HUD — wave
strip, pips, readouts, the mix-state readback line — is canvas-drawn by the game); the
status line at the boot screen's bottom reports the host's stages and every failure in red.
