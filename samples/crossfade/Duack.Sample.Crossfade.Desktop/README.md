# Duack.Sample.Crossfade.Desktop — Crossfade Demo (Desktop)

The desktop head of the crossfade sample: the same engine-free core the web head
plays (`Duack.Sample.Crossfade.Core` — tracks, presets, transport, gamepad focus),
wired to MonoGame DesktopGL adapters. The audio tree is the shared desktop
content (the same files the web head publishes), and the HUD is the committed
BMFont atlas — no content pipeline anywhere.

## Run

```
dotnet run --project samples/crossfade/Duack.Sample.Crossfade.Desktop
```

## Controls (identical to the web page)

| Input | Action |
|---|---|
| 1 / 2 / 3 | Play track 1 / 2 / 3 (crossfades in) |
| Space | Next track |
| P | Play / pause / resume (pause preserves position) |
| S | Stop (full teardown) |
| X | Crossfade toggle (equal-power ramp vs hard cut) |
| Esc | Quit |
| Gamepad stick / D-Pad | Move the focus highlight |
| Gamepad A | Activate the highlighted control |
| Gamepad B / X / Y | Stop / crossfade toggle / play-pause |
| Gamepad LB / RB | Previous / next crossfade duration (4s/8s/12s/16s) |
| Gamepad LT / RT | Previous / next track |
| Stick while volume focused | Adjust the master volume |

The duration presets, the transition meter (elapsed vs duration, from → to
readback), and the brief `looped` badge after a `Repeat = Track` restart are on
the HUD, matching the web page.
