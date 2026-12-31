---
name: mix-states
description: Duack named mix states — authoring per-bus target vectors with AudioConfigBuilder.WithMixState, applying instantly with MixStateManager.ApplyState or easing over a duration with TransitionTo (one-pole smoothing with crossfade-style telemetry — IsTransitioning, elapsed/duration, from/to), and how states compose with buses, ducking, and player settings. State targets are a multiplicative factor layer over the authored bus volumes, so they compose with user sliders instead of overwriting them. Use when a game needs named mix identities (peace, combat, low-health) over the same buses, including authoring them with a game-side enum adapter for typed state names.
metadata:
  duack: 0.2.0-preview.2
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.KNI
    - Duack.MonoGame.Web
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.2.0-preview.2). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Named Mix States

**Where this works**: Desktop and browser/WASM - state factors are a core layer under the bus table; the adapter only plays the result.

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM (KNI/Blazor)
dotnet add package Duack.MonoGame.Web --prerelease  # browser/WASM (MonoGame.Web preview)
```

## What a mix state is

A named vector of authored per-bus factors in the same flat bus table
buses live in — a "combat" state, a "low-health" state — authored in code, never
captured from runtime. Each factor **multiplies** that bus's authored volume (the
number the player's settings sliders write): `effective = master × bus × state
factor × duck × fade`. A state never overwrites the bus volume, so user settings
and states are independent layers that compose instead of racing. Buses the
state does not name keep their current factor, so a state changes only what it
declares.

## Setup (authoring)

```csharp
var config = new AudioConfigBuilder()
    .WithMixState("calm",   s => s.Bus("music", 1f).Bus("ambience", 1f))
    .WithMixState("combat", s => s.Bus("music", 0.4f).Bus("ambience", 0.6f))
    .Build();   // Build clamps every target to [0,1]
```

## Applying and transitioning

```csharp
var states = new MixStateManager(
    config.MixStates,
    musicManager.Buses,   // MusicManager.Buses — the music-side mixer
    sfxManager.Buses);    // SfxManager.Buses    — the SFX-side mixer

states.ApplyState("combat");          // instant: factors written this frame
states.TransitionTo("calm", 2f);       // eases over 2 seconds (0 or less = instant)

states.Update(deltaSeconds);           // once per frame, same delta the managers get —
                                      // unscaled, like fades and ducks

states.IsTransitioning;               // telemetry, crossfade pattern:
states.ElapsedSeconds;                //   0 .. DurationSeconds while a transition runs
states.DurationSeconds;
states.FromState; states.ToState;      // null outside a transition
states.CurrentState;                   // the settled state's name
```

A state writes **both** runtime mixers' factor layer (music and SFX own one bus
table each, seeded from the same config), so a transition moves the whole mix.
Each bus's factor eases from each mixer's own current factor, and a user slider
write to a bus mid-transition survives — the two layers live in separate state.

## How it composes

Factors are a **multiplicative layer** in the same single resolver: the authored
bus volume (user slider) × state factor, with duck contributions staying live on
top (never embedded in bus state), per-bus mute/pause and the master mute still
folding at resolution. `BusView` reports the composition fully — `Volume`
(authored), `StateFactor`, `DuckRatio`, `EffectiveGain`. Unknown state names
report loudly — `ApplyState`/`TransitionTo` return `false` and raise
`states.UnknownState` with the name, and the mix is left untouched.

A runnable version of the full pattern — authored states over the unified bus
table, an eased transition running while a music crossfade plays — rides the
story demos (`samples/Story/Duack.Sample.Story.Desktop`, `samples/Story/Duack.Sample.Story.Web`): the
engine-free `MixStateController` in the story sample's own core (`samples/Story/Duack.Sample.Story`) drives
"calm"/"combat" from the storyline, pinned headlessly by `Duack.Sample.Story.Tests`.
The dungeon sample (`samples/Dungeon`) runs the same pattern **gameplay-driven**:
its `MixStateSetup` driver reads the wave pressure around the player every frame
and eases `DungeonMix.Calm`/`DungeonMix.Combat` against each other with
hysteresis, pinned headlessly by `Duack.Sample.Dungeon.Tests`.

## Authoring states with a game enum

State names live in exactly two places you wrote yourself — the authoring call
and the runtime `ApplyState`/`TransitionTo` call — with no filesystem, library
fixed name, or third source of truth to drift from. That makes mix states the
best surface for a typed key, and the core takes strings, so the type lives in
your game as a small adapter. The dungeon sample ships the real one
(`samples/Dungeon/Duack.Sample.Dungeon/MixStateSetup.cs`, pinned headlessly by
`tests/Duack.Sample.Dungeon.Tests`):

```csharp
public enum DungeonMix { Calm, Combat }

public static class DungeonMixNameExtensions
{
    public static string Name(this DungeonMix mix) => mix.ToString().ToLowerInvariant();
}

// The driver's constructor takes the enum's vocabulary and runs the startup
// sync check (both directions) against the authored table before any
// transition fires — a drift fails fast at boot, not mid-wave:
public MixStateSetup(AudioConfig config, params BusMixer[] mixers)
{
    foreach (var mix in Enum.GetValues<DungeonMix>())
        if (!config.MixStates.ContainsKey(mix.Name()))
            throw new InvalidOperationException($"No authored mix state for {mix}.");
    foreach (var name in config.MixStates.Keys)
        if (!Enum.TryParse(name, ignoreCase: true, out DungeonMix _))
            throw new InvalidOperationException($"Authored state '{name}' has no {nameof(DungeonMix)} member.");
    // ...
}

// authoring
var config = new AudioConfigBuilder()
    .WithMixState(DungeonMix.Calm.Name(),   s => s.Bus("music", 1f))
    .WithMixState(DungeonMix.Combat.Name(), s => s.Bus("music", 0.4f))
    .Build();

// runtime — your enum, no raw strings at the call site:
states.TransitionTo(DungeonMix.Combat, seconds);
```

Why an enum over a constants class (`static class DungeonMixNames { public
const string Calm = "calm"; }`), which the other name surfaces use:

- **The closed set is the point.** `switch` over the enum warns when you add
  a third state and forget to author it; iterating
  `Enum.GetValues<DungeonMix>()` against `config.MixStates` at startup
  proves every state has authored targets. Constants have no set to
  enumerate and no missing-member warning.
- **No cross-assignment.** Any string constant can be passed where a state
  name is expected (`ApplyState(PlaylistNames.Battle)` compiles); an enum
  value from a different domain does not convert, so a `DungeonMix`
  cannot leak into a playlist or bus parameter.
- **A misspelling is a compile error, not a runtime report.**
  `UnknownState` still covers the seams (a state authored but never
  switched to, a removed config entry), but the typo class of miss never
  reaches runtime at all.

The enum does not sync itself: nothing stops an authored state and an enum
member from drifting apart, so check both directions once at startup —

```csharp
// every enum member has an authored state:
foreach (DungeonMix mix in Enum.GetValues<DungeonMix>())
    if (!config.MixStates.ContainsKey(mix.Name()))
        throw new InvalidOperationException($"No authored mix state for {mix}.");

// every authored state has an enum member (no dead entries):
var members = new HashSet<string>(
    Enum.GetValues<DungeonMix>().Select(mix => mix.Name()));
foreach (var name in config.MixStates.Keys)
    if (!members.Contains(name))
        throw new InvalidOperationException($"Authored state '{name}' has no enum member.");
```

(The dungeon sample's `MixStateSetup` constructor runs exactly this check —
the driver refuses to boot when the enum and the authored table disagree.)

The `Name()` mapping joins words without separators — a `LowHealth` member maps
to `"lowhealth"`, not `"low-health"` — so prefer single-identifier state names
and keep the mapping mechanical. Use an explicit `switch` inside `Name()` only
when a hyphenated spelling must be preserved (a shared config file, a debug
console); the startup sync check above catches spelling drift in either case.

The core stays string-keyed on purpose: `AudioConfig.MixStates` is a
`Dictionary<string, MixStateConfig>` that is cloned by the player-settings overlay, and every
other name surface (buses, contexts, playlists, duck sources) is string-keyed the same way.
The enum is your game's
vocabulary over that table, not a library type.
