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

- Input routes through the KNI platform's own input factory: the Blazor platform
  ships its concrete factory and discovers it at boot, so `Keyboard.GetState` and
  `GamePad.GetState` reach the browser with no registration in this head — and
  pads present at boot are picked up by the page's synthetic `gamepadconnected`
  re-dispatch (index.html) (#340).
- The host ticks the game from `requestAnimationFrame` with a variable time step, so the
  dash cooldown and every authored duration stay wall-clock accurate at any rAF rate.
- The audio layer (#336): the real `MusicManager` / `SfxManager` over the KNI backends
  (`MediaPlayerMusicBackend`, `WebAudioSfxBackend`), driven by the same `MixStateSetup`
  the desktop head runs; its readback line is drawn in the HUD bottom left, so the state
  machine stays verifiable while playtesting before any audio file exists.
