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
While the states ride the audio config, the change itself reads on screen: a compact state-colored
icon in the screen's bottom-right corner warms as combat engages and cools back on the release,
its color easing with the transition, an interrupted fade continuing from the color on screen —
and the state's name (COMBAT / CALM, the target's name mid-fade) rides beside the square in the
icon's own color, so the color's meaning is learnable in play (#351).
The shop's Grenade upgrade rides the same core (#345): the run's first shop always offers
it first — the first upgrade the player can make (#358) — and later shops draw the pool
at random but re-offer it while it's below its three-level max (the blast widening path,
#361). Bought, it lobs itself whenever its cooldown allows — no control row,
there is no input for it — flying at the chaser nearest the player, the pack the kiting
loop runs from; the last facing is only the empty-field fallback and the arrival clamps
inside the map (#357). The lob draws as a bigger quad in flight that flashes as it
closes on its arrival (#358), a faint ring at the blast radius — the owner's level's
radius, 60/85/110 through the shop levels (#361) — marking the burst's reach
around its arrival point (#351, #354) — and its blast kills every chaser inside the
arrival
point's radius at once, riding the existing kill juice, shake, and particles.

## Voice limits and cue variation

The dungeon is the portfolio's voice-limit and cue-variation showcase: the on-screen
**VOICES** row — the active/cap ratio (e.g. `0/8`) beside its own square gauge, one row
above the mix-state icon in the screen's bottom-right corner on the existing BMFont HUD,
the gauge filling with the voice pressure (empty at 0/8, full at the cap) — never
passes the cap of 8, the limiter stealing the oldest voice
rather than dropping a cue silently; the slot bars above the row (filled = live voices,
empty = free headroom) appear only while the limiter is under pressure — a burst or a
pile-up of kills — lingering a beat after it eases. Every kill — bullet, dash, or the grenade's burst —
draws its cue from an authored marble bag (`hit-1` / `hit-2` / `hit-3`, no back-to-back
repeats; a burst draws its pack's worth at once). The bag's composition and the cap ride the
same authored config (`DungeonAudio.BuildConfig()` → `config.Sfx.VoiceLimits`: global cap 8,
3 s lifetimes, oldest-voice stealing), aged with `SfxManager.Update` on unscaled time, and
the accounting is pinned headlessly in `tests/Duack.Sample.Dungeon.Tests`, the bars'
show/hide timing on the visibility model (#349, #353).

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

Everything here stays an audible no-op until the audio-content box lands the files — a
missing clip does not play — but the counter's accounting is real and visible now.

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
