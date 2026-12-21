# Duack.Sample.HoardArena.Web

KNI/Blazor WASM head of the hoarde arena — the same engine-free core
(`Duack.Sample.HoardArena`) and placeholder-rectangle gameplay as the desktop head: waves
of homing enemies, cooldown-gated shooting, enemy health, points, and the
wave-clear/next-wave seam. Music rides the platform `MediaPlayer` (HTML `<audio>`);
one-shot cues ride `WebAudioSfxBackend` (WebAudio `AudioBufferSourceNode`), each kill
draws a variation cue from the authored marble bag, and the wave-spawn sting ducks the
music. Like the desktop head, the sample leads with voice limits and cue variation: the
on-screen VOICES counter and its slot bars hold at or below the global cap of 8 under the
wave's real burst pressure, with the same shared bus vocabulary
(`WithBus("ambience", ...)`, `WithBus("ui", ...)`, un-routed cues on `sfx`) documented in
[the desktop README](../Duack.Sample.HoardArena.Desktop/README.md#voice-limits-and-cue-variation).

## Run

```
dotnet build samples/HoardArena/Duack.Sample.HoardArena.Web/Duack.Sample.HoardArena.Web.csproj -c Release
dotnet run --project samples/HoardArena/Duack.Sample.HoardArena.Web -c Release
```

The web head is not a solution member: it is built explicitly (CI compiles it by name,
#274), the same rule the portfolio's other web samples follow for their explicit CI step.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | `WASD` or arrow keys | Left stick or D-pad |
| Shoot (hold for auto-fire) | `Space` or `J` | `A` or right trigger |
| Start (boot screen) | Click anywhere / any key | Any pad button |

**Audio unlock:** browsers require a user gesture before audio can sound. Click anywhere
on the boot screen (or press any key / pad button) — the amber on-screen hint disappears
on the first real gesture. Chromium does not count a pad press as a user-activation
gesture, so a pad-started run needs one click or keypress before audio is audible;
Firefox resumes from the pad alone (the shared host's first-gesture resume, #160/#175/#177).

## Notes

- The library is rebuilt from the checked-in `audio-manifest.json` (`duackcli scan`
  output over the sample's own `Content/Audio`); browsers cannot enumerate directories.
- The web head runs a variable timestep (one update per animation frame with the real
  elapsed time), so the wave-clear delay stays wall-clock accurate even when the browser
  delivers frames slowly.
- Voice limits (global cap 8, oldest stealing, the authored lifetimes in
  `ArenaAudio.BuildVoiceLimits`) bound the WebAudio burst; the on-screen VOICES counter
  and its slot bars show the cap holding under gameplay.

The desktop counterpart is `samples/HoardArena/Duack.Sample.HoardArena.Desktop`.
