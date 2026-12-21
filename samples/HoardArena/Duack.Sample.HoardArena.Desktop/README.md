# Duack.Sample.HoardArena.Desktop

MonoGame DesktopGL head of the hoarde arena — the sample portfolio's first playable game.
Placeholder rectangles over the engine-free core `Duack.Sample.HoardArena` (the same
`ArenaController` the web head runs): waves of homing enemies, cooldown-gated shooting,
enemy health, points, and the wave-clear/next-wave seam.

## Voice limits and cue variation

This sample is the portfolio's voice-limit and cue-variation showcase, and the README
leads with it because it is the point. Hold fire under wave pressure: the on-screen
**VOICES** counter — pixel-glyph digits plus one slot bar per capped voice — never passes
the cap of 8. The limiter steals the oldest voice rather than dropping a cue silently, and
the counter's accounting is pinned headlessly: the wave's real burst (cooldown-gated shots
plus kill stings, each voice alive for its authored 3 s) demands far more than 8 overlapping
voices, and `SfxManager.ActiveVoiceCount` reaches the cap and never exceeds it. After the
burst stops, the authored lifetimes age every voice out and the bars drain to empty.

Every kill draws its cue from an authored marble bag (`hit-1` / `hit-2` / `hit-3`, no
back-to-back repeats), so consecutive kills never sound the same even under an identical
shot cadence — cue variation audible under gameplay, not a button demo. The bag's
composition is authored config in `ArenaAudio` (`ArenaAudio.KillCues`), and the bag draws
are pinned headlessly: two full cycles cover every authored cue exactly twice, never
repeating the previous draw.

The arena follows the portfolio's shared bus vocabulary, the same snippet every sample
README repeats:

```csharp
var config = new AudioConfigBuilder()
    .WithBus("ambience", 0.8f)   // world audio: region loops, weather
    .WithBus("ui", 0.9f)         // interface cues: menus, clicks
    .Build();
// A play routed to "ambience" is world audio, one routed to "ui" is interface;
// an un-routed play — every shot and kill cue in this arena — lands on sfx.
```

The arena's voice cap rides the same authored config
(`ArenaAudio.BuildConfig()` → `config.Sfx.VoiceLimits`, global cap 8, oldest-voice
stealing), which both heads pass to `SfxManager` and age with `SfxManager.Update` on
unscaled time. The pixel-glyph HUD the counter draws with — digit, button, and voice-slot
rendering — lives in the engine-free core (`PixelGlyphHud`), salvaged from the button-only
concurrency sample before that project is removed, so other samples can borrow the same
no-asset renderer.

## Run

```
dotnet run --project samples/HoardArena/Duack.Sample.HoardArena.Desktop -c Release
```

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | `WASD` or arrow keys | Left stick or D-pad |
| Shoot (hold for auto-fire) | `Space` or `J` | `A` or right trigger |
| Quit | `Esc` | — |

## The loop

A wave spawns (wave 1 fields 3 enemies, +1 per wave), the enemies home toward the player,
and shooting kills each after two hits. The last kill of a wave clears it — the HUD shows
WAVE CLEAR with a countdown — and the next wave spawns after an authored delay with the
battle-start sting ducking the music. Score climbs 10 points per kill. The gameplay loop
is the pure, headless-pinned `ArenaController` in the sample's core (pinned by
`tests/Duack.Sample.Tests`) — the web head runs the exact same simulation.

## What it demonstrates

- **Voice limiting under real gameplay**: a global cap of 8 held by the limiter while the
  wave's burst demands far more, shown live by the on-screen counter and slot bars and
  pinned headlessly (#275).
- **Cue variation through the bag**: each kill draws from an authored `MarbleBag` with no
  immediate repeats, so the machine-gun effect never happens even under sustained fire
  (#275).
- **An engine-free game core**: every gameplay rule (wave lifecycle, shooting, health,
  points) lives in `Duack.Sample.HoardArena` with zero engine references; the head only
  translates input, wires audio adapters, and draws the rectangles the core's
  `PixelGlyphHud` emits. The wave-clear/next-wave seam is an explicit frame event the
  gameplay-driven mix states (#171) will ride.
- **Two-directory convention with no registration**: `AudioLibrary.ScanDirectory` reads
  `Content/Audio/SFX/` and `Content/Audio/Tracks/`; the arena reuses the existing sample
  cues (agents author no audio).
- **`SfxManager` on the standard `sfx` path**: every shot plays a cue by name through
  `SoundEffectSfxBackend` without ducking (a machine-gun duck pulse would pump the
  music); the wave-spawn sting ducks the music — the gameplay-driven duck.
- **Auto-built playlists + `MusicManager`**: the battle track loops as the arena music.
- **Keyboard + controller parity (#160)**: both devices feed the same `ArenaInput`.

## Content layout

Audio comes from the sample's own Content tree (per-sample ownership, exp 16 #268):
`samples/HoardArena/Duack.Sample.HoardArena/Content/Audio/` — `SFX/` (the hit variants
and battle-start sting, reused from the story sample's cues) and `Tracks/` (the battle
loop). After adding files, regenerate the manifest:

```
dotnet run --project tools/DuackCli -- scan samples/HoardArena/Duack.Sample.HoardArena/Content/Audio
```

The web counterpart is `samples/HoardArena/Duack.Sample.HoardArena.Web`. Audio sources
are credited in [samples/AUDIO_ATTRIBUTIONS.md](../../samples/AUDIO_ATTRIBUTIONS.md).
