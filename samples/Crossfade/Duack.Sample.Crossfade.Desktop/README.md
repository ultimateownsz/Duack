# Duack.Sample.Crossfade.Desktop — Crossfade Demo (Desktop)

The desktop head of the crossfade sample: the same engine-free core the web head
plays (`Duack.Sample.Crossfade.Core` — tracks, presets, transport, gamepad focus),
wired to MonoGame DesktopGL adapters. The audio tree is the shared desktop
content (the same files the web head publishes), and the UI is a Gum Forms
card mirroring the web page — no content pipeline anywhere.

## Run

```
dotnet run --project samples/Crossfade/Duack.Sample.Crossfade.Desktop
```

## Controls (identical to the web page)

Every control of the two section columns, per input:

| Action | Mouse & keyboard | Gamepad |
|---|---|---|
| Play track 1 / 2 / 3 | Left-click the track row, or `1` / `2` / `3` | Move the highlight to the track row, then `A` |
| Previous track | `< Previous` button | `LT` or the `< Previous` button |
| Play / pause / resume (pause preserves position) | `P` | `Y` or the transport button |
| Stop (full teardown) | `S` | `B` or the `Stop` button |
| Next track | `Space` | `RT` or the `Next >` button |
| Crossfade toggle (ramp vs hard cut; audible on the next switch) | `X` or left-click the `Crossfade enabled` checkbox | `X` or the checkbox |
| Crossfade duration 4s / 8s / 12s / 16s | Left-click the preset buttons | `LB` (shorter) / `RB` (longer) |
| Master volume | Left-drag the vertical slider | `R-Stick` (up/down, from anywhere) |
| Move the focus highlight | — | `L-Stick` / D-Pad |
| Activate the highlighted control | — | `A` |
| Quit | `Esc` | — |

The duration presets, the transition meter (elapsed vs duration, from → to
readback), and the brief `looped` badge after a `Repeat = Track` restart are on
the card, matching the web page.

## Where the audio lives

The tracks come from this sample's own Content tree (exp 16 #268): every sample owns its
audio inside its core project — `samples/Crossfade/Duack.Sample.Crossfade/Content/Audio/` — so no
sample borrows another's files. The build copies it into this executable's `Content/Audio/`.
To try the sample with your own audio, drop files into that tree (`Tracks/` for ogg loops),
regenerate its manifest with
`dotnet run --project tools/DuackCli -- scan samples/Crossfade/Duack.Sample.Crossfade/Content/Audio`,
and rebuild.
