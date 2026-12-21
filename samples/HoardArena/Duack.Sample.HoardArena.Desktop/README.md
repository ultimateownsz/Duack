# Duack.Sample.HoardArena.Desktop

MonoGame DesktopGL head of the hoarde arena — the sample portfolio's first playable game.
Placeholder rectangles over the engine-free core `Duack.Sample.HoardArena` (the same
`ArenaController` the web head runs): waves of homing enemies, cooldown-gated shooting,
enemy health, points, and the wave-clear/next-wave seam.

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
`tests/Duack.Sample.Tests`) — the web head runs the exact same simulation. Voice limits,
kill-cue variation through the marble bag, and the visible active-voice counter ride the
pixel-glyph HUD in a later change (#275).

## What it demonstrates

- **An engine-free game core**: every gameplay rule (wave lifecycle, shooting, health,
  points) lives in `Duack.Sample.HoardArena` with zero engine references; the head only
  translates input, wires audio adapters, and draws rectangles. The wave-clear/next-wave
  seam is an explicit frame event the gameplay-driven mix states (#171) will ride.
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
