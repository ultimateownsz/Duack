---
name: ducking
description: Sidechain ducking in Duack - DuckMixer, named duck sources (sfx, dialogue), attack/hold/release, Pulse/SetDuck/ReleaseDucks/IsDuckReady, ReloadSources (host-driven), and gating scene transitions on duck recovery. Use when implementing music ducking, sidechain compression, dialogue ducking, or scene-switch duck handling.
metadata:
  duack: 0.1.0-preview.9
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.KNI
    - Duack.MonoGame.Web
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.1.0-preview.9). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Sidechain Ducking

**Where this works**: Desktop and browser/WASM - duck mixing runs in the core; the adapter only plays the result.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM (KNI/Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # browser/WASM (MonoGame.Web preview)
```

Duack ducks music when SFX/dialogue play, using a `DuckMixer` of named sources. Each source
eases toward its target ratio with an exponential time constant (attack when ducking down,
release when coming back up); active sources combine multiplicatively. Ducks apply to the
music bus, under the master — the master and SFX bus are unaffected.

Use `ReleaseDucks()` for scene
switches where you want the incoming track at full volume immediately (hard reset), and
`IsDuckReady()` to gate visual transitions on duck recovery (natural gate).

## DuckSourceConfig

```csharp
public class DuckSourceConfig
{
    public float Ratio { get; set; } = 0.3f;          // target music ratio while active (0=silent,1=no duck)
    public float AttackSeconds { get; set; } = 0.06f; // time constant easing down
    public float HoldSeconds { get; set; } = 0f;      // how long to stay ducked; 0 = release immediately
    public float ReleaseSeconds { get; set; } = 0.35f;// time constant easing back up
}
```

Configured under `MusicConfig.DuckSources` (keyed by source name: "sfx", "dialogue", ...).

## DuckMixer API

| Method | Purpose |
|---|---|
| `SetSource(name, config)` | Register/replace a source. |
| `ReloadSources(IEnumerable<KVP>)` | Host-driven: swaps params in place, preserves active/pulse/current-ratio; adds new, drops removed. |
| `Set(name, active)` | Hold a source ducked on/off (dialogue open/close). |
| `Pulse(name, holdSeconds = -1)` | Duck for hold (or configured hold), then release. |
| `ReleaseAll()` | Immediately release every source (no easing tail). |
| `IsReady(threshold = 0.99)` | True when combined ratio >= threshold. |
| `Update(deltaSeconds)` | Advance all sources; call per frame. |
| `EffectiveRatio` | Combined ratio applied to music (1 = no ducking). |
| `GainReduction` / `Attenuation` | Combined gain reduction / attenuation applied to music ($1 - \text{EffectiveRatio}$). |

## MusicManager ducking facade

```csharp
manager.Pulse("sfx");                 // duck for configured hold
manager.Pulse("sfx", 0.5f);           // duck for 0.5s
manager.SetDuck("dialogue", true);    // hold ducked
manager.SetDuck("dialogue", false);   // release
manager.ReleaseDucks();               // instant release (scene switch)
manager.IsDuckReady(0.99f);           // recovered?
manager.DuckRatio;                    // current combined ratio
manager.GainReduction;                // current gain reduction (1 - DuckRatio)
```

## Typical patterns

### SFX auto-duck (SfxManager)
`SfxManager.Play` pulses the configured duck source (default "sfx") on every successful play.
Unknown cues / backend refusals never duck.

### Dialogue ducking
```csharp
// dialogue starts
manager.SetDuck("dialogue", true);
// dialogue ends
manager.SetDuck("dialogue", false);
```

### Scene switch — two complementary patterns

**Hard reset** — instant recovery, incoming track at full volume from frame one:
```csharp
if (frame.Music is not null)
{
    manager.ReleaseDucks();   // instantly reset all sources
    manager.Play(frame.Music);
}
```

**Natural gate** — preserve smooth release curve, defer visuals:
```csharp
if (frame.Music is not null) manager.Play(frame.Music);
// in Update/Draw:
if (story.Scene != displayedScene && manager.IsDuckReady())
    displayedScene = story.Scene;
```

## Composition

Final music volume = `MusicVolumeMath.Effective(master, contextScale, duckRatio, fade)`,
clamped [0,1]. Duck ratio multiplies whatever track is active, including during crossfades.

## Hot reload (host integration)

Duack has **no built-in file watching**. A host that wants live editing can re-parse the
config and rebuild duck sources without losing state:
```csharp
var newSources = config.Music.DuckSources;   // IEnumerable<KVP>
// DuckMixer.ReloadSources(newSources) — or rebuild MusicManager and call ReloadSources on its mixer
```
`ReloadSources` keeps active/pulse/current-ratio continuous; new sources added, removed dropped.

## Tips

- Short attack (60ms) pulses fired mid-crossfade must not glitch — test on web.
- `ReleaseAll` snaps `CurrentRatio` to 1 and `EffectiveRatio` to 1 (no easing tail).
- `IsReady` defaults to 0.99 threshold (~inaudible duck).

## Studio & sound engineering concepts

Duack's ducking model maps directly to classical audio engineering:
- **Duck source**: Sidechain compressor (a compressor triggered by an external sidechain input signal such as dialogue or SFX).
- **Attack, hold, release**: Verbatim compressor envelope timing parameters (attack time constant easing down, hold window, release time constant easing back up).
- **Ratio**: Compressor ratio ($n:1$) determining target gain reduction / attenuation while triggered.
- **Attenuation / Gain Reduction (GR)**: The effective reduction in amplitude applied to the music bus.

One correctness rule: pass **unscaled** delta time to every `Update` — ducks (and fades, and
mix-state transitions) must keep running while the game clock is paused or slowed; a scaled
delta freezes or warps the ease.

See also: `crossfade` (ducking during transitions), `audio-core`, `mix-states`.
