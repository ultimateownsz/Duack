---
name: crossfade
description: "Duack crossfades and scene transitions — sequential crossfades between any number of tracks, desktop (overlap) vs web (sequenced) backends, playlists, ducking during transitions, hard-reset vs natural-gate patterns. Triggers on: crossfade, scene transition, MusicManager.Play, ReleaseDucks, IsDuckReady, sound effects (SFX) ducking delay."
metadata:
  duack: 0.2.0-preview.2
  packages:
    - Duack
    - Duack.MonoGame
    - Duack.KNI
license: MIT
---

Version note: the `duack` metadata field above names the Duack package version these
samples were verified against (0.2.0-preview.2). If your installed package is newer,
re-copy this skill after checking [`MIGRATION.md`](../MIGRATION.md).

# Duack — Crossfades and Scene Transitions

**Where this works**: Desktop and browser/WASM - desktop backends overlap the outgoing and incoming track; the web head fades out, then in (sequenced).

Install the packages this feature needs (add the adapter for your target -
both adapters only if you ship both heads):

```sh
dotnet add package Duack --prerelease
dotnet add package Duack.MonoGame --prerelease   # desktop (MonoGame/KNI desktop)
dotnet add package Duack.KNI --prerelease        # browser/WASM
```

## 1. Overview

Duack supports **sequential crossfades between any number of tracks**. You do not need to
pre-queue all tracks — each call to `MusicManager.Play()` triggers an independent crossfade
from whatever is currently playing to the new track.


- Judge a transition by how it felt at its worst moment and its final moment, not by the average.
- A hard cut between tracks creates a jarring peak (silence gap) that players remember; an
equal-power crossfade smooths the peak so the transition reads as seamless. The ear notices a
gap instantly. The 3.5 s default makes the out-of-the-box blend hearable as an actual
crossfade; author a shorter fade (1-1.5 s) explicitly for a snappier scene switch, and reserve
longer fades for deliberate mood shifts.

### Runnable reference: the crossfade sample

The crossfade sample ships two web heads beside the engine-free core
(`Duack.Sample.Crossfade`), both in `Duack.slnx` (`tests/Duack.Sample.Crossfade.Tests` pins the
core, not the heads):

- `samples/Crossfade/Duack.Sample.Crossfade.KNI` — the KNI / Blazor WASM head: track
  selection, 4s/8s/12s/16s crossfade presets, a live toggle (crossfade vs hard cut), and
  a transition meter driven by `IsTransitioning` / `TransitionElapsedSeconds` /
  `TransitionDurationSeconds`. Read its source before hand-authoring KNI web wiring —
  the backend construction (`MediaPlayerMusicBackend(new AudioElementMediaPlayerHost(),
  contentRoot: "Content/Audio/Tracks", extension: ".ogg")`, the shared `duack-music.js`
  bridge), the manifest-based
  library, and the manifest → playlist flow are all there.
- `samples/Crossfade/Duack.Sample.Crossfade.Web` — the MonoGame.Web head (browser-wasm +
  WebGL2, `Duack.MonoGame.Web`): the same card as head-owned plain HTML, the music on
  the `duack-music.js` bridge behind `AudioElementMediaPlayerHost`, and the same
  manifest → playlist flow. Read it before hand-authoring MonoGame.Web wiring.
  Starting a real game from this sample: the staging gotcha in `adapters`
  (fresh publishes stage nothing unless the build's copies register with
  MonoGame's manifest) is the one that bites a fresh checkout.

A desktop head ships beside it — `samples/Crossfade/Duack.Sample.Crossfade.Desktop` —
the same core over MonoGame DesktopGL adapters (`SoundEffectClipLibrary` +
`SoundEffectMusicBackend`) with a Gum Forms UI mirroring the web page's card. Input
does NOT go through Gum's Forms keyboard/gamepad registration: the heads drive the
sample's own engine-free focus model (a highlight the stick/D-Pad moves and A
activates, drawn as a ring around the focused control on desktop), with the master
volume on the RIGHT stick and the keyboard shortcuts kept for parity (#250). Gum and
KernSmith are sample-only dependencies - the library stays code-only: the reference
for wiring the core on a desktop engine with a real UI. `tests/Duack.Sample.Story.Tests`
and `tests/Duack.Sample.Crossfade.Tests` pin the story and crossfade samples' own cores, not the heads.

The same demo runs in the browser (GitHub Pages): the crossfade demo listed in the README's samples table. Browsers suspend audio until a user gesture, so the demo starts on a click.

## 2. Basic usage

```csharp
var playlists = new PlaylistConfig();
playlists.Playlists["overworld"] = new PlaylistDefinition
{
    Tracks = { new PlaylistTrack { Name = "overworld", Context = "Overworld", FadeInSeconds = 0.4f, FadeOutSeconds = 0.25f } },
    Repeat = PlaylistRepeatMode.Track,
};
playlists.Playlists["battle"] = new PlaylistDefinition
{
    Tracks = { new PlaylistTrack { Name = "battle", Context = "Battle", FadeInSeconds = 0.4f, FadeOutSeconds = 0.25f } },
    Repeat = PlaylistRepeatMode.Track,
};
playlists.Playlists["hospital"] = new PlaylistDefinition
{
    Tracks = { new PlaylistTrack { Name = "hospital", Context = "Overworld", FadeInSeconds = 0.4f, FadeOutSeconds = 0.25f } },
    Repeat = PlaylistRepeatMode.Track,
};

var config = new AudioConfigBuilder()
    .WithCrossfadeSeconds(1.5f)
    .Build();

var manager = new MusicManager(backend, new MusicPlaylistController(playlists), config.Music);

manager.Play("overworld");  // uses AudioConfig.Music.CrossfadeSeconds + track fades
manager.Stop(fadeOutSeconds: 0.5f);

// Each Play() is an independent crossfade:
manager.Play("overworld");   // overworld track plays (loops)
manager.Play("battle");      // crossfade overworld → battle (1.5s)
manager.Play("hospital");    // crossfade battle → hospital (1.5s)
manager.Play("overworld");   // crossfade hospital → overworld (1.5s)
```

## 3. How crossfades work

### Desktop (MonoGame) — `SupportsOverlap = true`

Two tracks overlap during the crossfade:
1. Current track demoted to "outgoing" (fading out)
2. New track starts at volume 0 (fading in)
3. Both volumes follow the equal-power curve (`CrossfadeMath.EqualPower`)
4. After `CrossfadeSeconds`, outgoing is stopped and disposed

If a new `Play()` arrives mid-crossfade, the old outgoing is stopped and the current active
becomes the new outgoing. The new track starts at volume 0 and crossfades in.

The outgoing track's fade-out defaults to a FAST 0.2 s ease (not `CrossfadeSeconds`) —
`MusicManager`'s precedence is: the `Play` call's transition override > the outgoing
track's authored `FadeOutSeconds` > the fast-fade default. An un-authored fade-out is
heard as a hard cut, not a crossfade ("no crossfade at all"), so the documented
both-volumes-over-`CrossfadeSeconds` overlap requires authoring `FadeOutSeconds` on the
playlist tracks: the crossfade sample authors it at the full selected window (and 0 for
the toggle-off hard cut). The incoming fade is unaffected: it
follows `CrossfadeSeconds` (or the track's authored `FadeInSeconds` / the call's
`fadeInSeconds`) as usual.

### Web (KNI and MonoGame.Web) — `SupportsOverlap = false`

Single-track player (HTML `<audio>` / MediaPlayer). Transition is sequenced:
1. Current track fades out over `CrossfadeSeconds / 2`
2. Back end swaps to the new track
3. New track fades in over `CrossfadeSeconds / 2`

Total wall-clock time is the same as desktop (`CrossfadeSeconds`).

**This is a property of the web MODEL, not of KNI.** Any backend whose music rides one
browser music resource — a single `<audio>` element or `MediaElementSource` — cannot
overlap two tracks, so it reports `SupportsOverlap = false` and the sequencer drives the
fades, whatever engine sits above it. The shipped MonoGame.Web adapter
(`Duack.MonoGame.Web`, one `<audio>` element behind the `duack-music.js` bridge) behaves
the same as KNI's (exp 17, #297) and inherits this section, not a new behavior model.

### Transition telemetry (backend-agnostic)

`MusicManager` exposes the same transition timeline on both back ends, computed
differently under the hood but consumed identically:

- `IsTransitioning` — true while a crossfade is in flight
- `TransitionFromTrack` / `TransitionToTrack` — the two tracks in the current transition
  (not the playlist contents; membership lives in `PlaylistConfig` / the controller).
  `TransitionFromTrack` is null when the transition has no outgoing track — a fresh
  fade-in starts from silence, not from another track
- `TransitionElapsedSeconds` / `TransitionDurationSeconds` — elapsed and total seconds for
  one timeline: on desktop it spans the overlap; on web it composes the fade-out and fade-in
  phases. Their ratio is a valid progress value on either backend.

```csharp
// Backend-agnostic progress gate: identical code on desktop and web.
if (manager.IsTransitioning)
{
    var progress = manager.TransitionElapsedSeconds / manager.TransitionDurationSeconds;
    // e.g. hold the old scene's visuals until the new track is audible
}
```

Telemetry does not remove the acoustic difference: desktop overlaps two live tracks,
web is still a single-instance player (fade-out → swap → fade-in). It removes the
observable difference — transition-gated logic writes once and runs on both.

## 4. Ducking during transitions

The `DuckMixer` handles side chain ducking independently. When an SFX plays, it pulses the
duck ratio. The duck applies to whatever track is currently active (including during
cross fades).

### Two complementary patterns

**Hard reset** — call `ReleaseDucks()` on scene switch:
```csharp
if (frame.Music is not null)
{
    manager.ReleaseDucks();  // immediately reset all duck sources
    manager.Play(frame.Music);
}
```
The duck recovers instantly (no easing tail), so the incoming track starts at full volume
from frame one. Best when you want the incoming track at full volume immediately.

**Natural gate** — skip `ReleaseDucks()` and gate the visual transition on `IsDuckReady()`:
```csharp
if (frame.Music is not null)
{
    manager.Play(frame.Music);  // crossfade starts immediately
}
// In Draw or Update, defer the visual scene change:
if (story.Scene != displayedScene && manager.IsDuckReady())
{
    displayedScene = story.Scene;  // only switch visuals once duck has recovered
}
```
The duck eases back over its release tau, and the visual changes once it has recovered.
Best when you want to preserve the duck's smooth release curve.

### Ducking API reference

| Method | Description |
|---|---|
| `MusicManager.Pulse(source, hold)` | Ducks a source for its configured hold |
| `MusicManager.SetDuck(source, active)` | Holds a source ducked on/off |
| `MusicManager.ReleaseDucks()` | Immediately releases all duck sources (no easing) |
| `MusicManager.IsDuckReady(threshold)` | True when combined duck ratio ≥ threshold (default 0.99) |
| `MusicManager.DuckRatio` | Current combined duck ratio |

## 4b. Pause and resume during transitions

`MusicManager.Pause()` / `Resume()` / `IsPaused` (Duack #67) pause the music without tearing down
the active track, preserving the exact position:

- **Desktop**: the active `SoundEffectInstance` pauses in place; the clip clock freezes with it,
  so `Position` stops advancing and `Resume()` continues from the paused spot.
- **Web**: the element's own pause/resume; `Position` is the element's real clock, frozen while
  paused. A resume seek that fires while the element is loading its `src` (e.g. at a swap) is
  refused once and retried by the backend's verify loop until it sticks.
- **Pause vs Stop**: pausing preserves the exact position; `Stop()` is the full teardown (clears
  transition state). Keep the two controls distinct in UI. Pausing mid-crossfade freezes the
  WHOLE state machine - the fade holds at the pause intersection (both instances on desktop, the
  element plus the sequencer on web), `IsTransitioning` stays true with a frozen elapsed, and
  `Resume()` continues the fade from there; a paused mix's transition meter freezes with it.

The crossfade sample demos this with ONE state-driven transport button (`P` key): ▶ Play when
stopped → ⏸ Pause while playing (preserves position) → ▶ Resume while paused, next to a separate
Stop button (`S` key) for the full teardown — so pause/resume is testable head-to-head with the
crossfade without a game project.

## 5. Playlists for automatic sequencing

For multi-track sequences (e.g., battle intro → battle loop → victory):

```csharp
playlists.Playlists["battle-sequence"] = new PlaylistDefinition
{
    Tracks = {
        new PlaylistTrack { Name = "battle-intro", Context = "Battle" },
        new PlaylistTrack { Name = "battle-loop", Context = "Battle" },
        new PlaylistTrack { Name = "victory", Context = "Battle" },
    },
    Repeat = PlaylistRepeatMode.Off,   // stop after victory
    Shuffle = PlaylistShuffleMode.Off,  // play in order
};
manager.Play("battle-sequence"); // plays intro → loop → victory, crossfading between each
```

Tracks advance automatically when the current track finishes. `Repeat` and `Shuffle` control
the advancement behavior.

## 6. Scene transitions in practice

The desktop sample demonstrates the full pattern:

```csharp
private void ApplyFrame(StoryFrame frame)
{
    // Release ducks on scene switch so the incoming track starts clean
    if (frame.SceneChanged || frame.Music is not null)
        manager.ReleaseDucks();

    // Cut lingering SFX on scene switch (e.g., long dialog cue) so no one-shot
    // survives into the new screen
    if (frame.SceneChanged)
        sfx.Stop();

    // Battle-start sting: the crossfade starts on the cue's frame while the old
    // screen is still up — the intro screen loads with the battle track running
    if (frame.Sfx == StoryController.BattleStartCue
        && manager.CurrentTrack?.Name != StoryController.BattlePlaylist)
        manager.Play(StoryController.BattlePlaylist, fadeInSeconds: StoryController.BattleIntroSeconds);

    if (frame.Music is not null && manager.CurrentTrack?.Name != frame.Music)
    {
        manager.Stop();                    // the old track is never heard on the new screen
        manager.Play(frame.Music, fadeInSeconds: 0.8f);
    }

    if (frame.Sfx is not null)
    {
        sfx.Stop();                        // never let one cue bleed into the next
        sfx.Play(frame.Sfx, frame.Pitch, duck: true, bus: frame.Bus);
    }
}
```

In the sample no frame ever mixes a cue with a scene or music switch — each cue rings on
the screen it belongs to, and every screen loads clean — so story cues duck unconditionally.

## 7. Clean transitions: no leftover audio on the new screen

A scene change should never let the previous track or SFX bleed into the new screen. Two
complementary tools:

1. **Cut lingering SFX** before playing the next one (and on every scene change):
   ```csharp
   if (frame.Sfx is not null) sfx.Stop();   // hard cut, previous one-shot never bleeds
   if (frame.SceneChanged) sfx.Stop();
   ```
2. **Music** — choose one of:
   - **Crossfade early**: start the new track during the outgoing screen's tail so it is
     already playing (and the old one gone) when the new screen appears. Example: on the
     battle-start cue, crossfade overworld→battle over the 1.2s intro:
     ```csharp
     if (frame.Sfx == BattleStartCue && manager.CurrentTrack?.Name != "battle")
         manager.Play("battle", fadeInSeconds: BattleIntroSeconds);
     ```
   - **Hard stop + fade in**: when an early crossfade is not possible, stop the old track
     instantly and fade the new one in:
     ```csharp
     if (frame.Music is not null && manager.CurrentTrack?.Name != frame.Music)
     {
         manager.Stop();                       // old track gone this frame
         manager.Play(frame.Music, fadeInSeconds: 0.8f);
     }
     ```

The `CurrentTrack?.Name` guard prevents re-triggering a track that is already
playing. It compares a track name to a playlist name, so it only holds when the
playlist is a single-track playlist named after its track (the auto-built scene
playlists are exactly that). For a multi-track playlist, guard on
`manager.CurrentPlaylistName != frame.Music` instead: `CurrentTrack?.Name` is
the track inside the playlist and never equals the playlist name, so the guard
would call `Play` on every frame and restart the sequence from the top.
`Play` with an unknown playlist name silently stops the running music;
`manager.PlaylistFellBack` reports the requested name so the miss is findable.

## 8. Key insight: Play() and Next() trigger the transition immediately

`MusicManager.Play()` and `MusicManager.Next()` both call `Update(0f)` internally, so the
transition starts on the same frame instead of waiting for the next `Update()` call. This
ensures the audio track plays right after the last action in the previous scene.

While a `Stop(fadeOutSeconds)` fade is running, `IsTransitioning` is true and
`TransitionElapsedSeconds`/`TransitionDurationSeconds` report the stop fade's timeline.

## 8a. Manager lifetime

`MusicManager` implements `IDisposable`: `Dispose()` unsubscribes the backend's
`TrackEnded` and the playlist controller's completion forwarding, so a backend that
outlives its manager (a shared adapter across heads, a reused harness) cannot fire into
a dead manager. Dispose is safe to call twice; afterwards the playback-driving methods
(`Play`, `Next`, `Stop`, `Pause`, `Resume`, `Update`, `Seek`) throw
`ObjectDisposedException`. Disposing the manager does not stop the backend itself.

## 9. Limitations

- **Max 2 simultaneous tracks** (during a crossfade). You cannot have 3+ tracks playing at
  once. But sequential transitions are unlimited — chain as many `Play()` calls as needed.
- **No pre-queuing**: You call `Play()` when the transition should happen. For automatic
  multi-track sequencing, use `PlaylistConfig` with `Repeat` and `Shuffle`.
- **Crossfade duration**: Configured via `AudioConfigBuilder.WithCrossfadeSeconds(seconds)`.
  Default is 3.5s. Both desktop and web use the same duration.
- **Per-call overrides**: `Play(name, fadeInSeconds: seconds)` / `Stop(fadeOutSeconds)` override the config
  duration for that transition. Pass `null` (the default) to honour `AudioConfig.Music.CrossfadeSeconds`.
  (`Play` also takes `startIndex` / `startPosition` before `fadeInSeconds`, so pass the fade by name.)
- **Track entry/exit fades**: Use `PlaylistTrack.FadeInSeconds` / `FadeOutSeconds` to smooth track starts/stops. `MusicManager` applies these for both overlap and sequenced backends (including web/KNI). Example: set `FadeInSeconds = 0.4f`, `FadeOutSeconds = 0.25f` on tracks for a polished feel.
- **Web (KNI)**: Single-track player (fade-out → swap → fade-in). Each transition costs
  `CrossfadeSeconds` total. The sequencing logic is identical to desktop. Always use Duack's C# API (`MusicManager`/`PlaylistTrack`) in games — do not hand-roll fades with raw browser `<audio>`/JS.
- **Ducking during crossfades**: The duck ratio applies to whatever track is active. During
  a crossfade, both outgoing and incoming tracks are affected by the current duck ratio. Use
  `ReleaseDucks()` before a scene switch to ensure the incoming track starts at full volume.
- **Dialog SFX overlap**: Long SFX (like dialog cues) should be cut with `sfx.Stop()` on
  scene switch to prevent audio overlap with the next track's crossfade.

## 9a. Browser/WASM UI pitfalls (web heads)

The game-clock race and the debug-runtime split are adapter wiring, not
crossfade logic - see the `adapters` skill's web-specific concerns. What remains
here is transition UI: a meter, progress bar or volume thumb the game drives
per frame. Three things break such UI in a Blazor/KNI web head that desktop
never sees - the crossfade sample (`samples/Crossfade/Duack.Sample.Crossfade.Web`) carries
the working code for all three.

**The game clock races the wall clock when the host delivers ticks slowly.** KNI's
default fixed timestep drains a slow host tick into up to ~29 catch-up updates of
`TargetElapsedTime` each, so a browser that delivers `requestAnimationFrame` at a
few fps runs the simulation 8-16x faster than the wall clock - a 4s crossfade
compresses into ~1s of erratic bursts and the transition meter flickers. Run the web
head at variable timestep (`IsFixedTimeStep = false`): exactly one update per tick
with the real elapsed time, so `MusicManager.Update(dt)` always advances by wall-clock
seconds and fade durations stay accurate on every browser.

**Debug builds interpret, and only Chromium gets the slow interpreter.** A Debug
build (or a Development environment) serves the debug runtime so DevTools can step;
only Chromium supports that debugging protocol, so Chromium runs the WASM
interpreter (several times slower ticks) while Firefox gets the JIT and masks the
problem. The giveaway is the `Debugging hotkey: Shift+Alt+D` console line - if it
prints, you are not testing real speed. Verify timing work in Release.

**Per-frame UI values must not ride Blazor's render pipeline.** Blazor's render
batches land late on Chromium: a meter width keeps its old value mid-fade and pops
to the end state only after the fade finishes, and stale batches occasionally
overwrite fresh ones (flashing) - Firefox applies the same batches on time and
masks the bug. Apply per-frame values straight from the game tick through the
SYNCHRONOUS interop (`IJSInProcessRuntime.Invoke`, e.g. a small
`duackSetMeter(outPct, inPct)` helper setting the bars' `style.width`), inside the
tick that computed them, and keep per-frame values out of the render tree entirely
so no batch can ever carry a stale one. Re-renders stay for the labels, throttled
to ~30fps.

**An interacted input keeps its own DOM value on Chromium.** Once a user has touched
a range input (the volume slider), Chromium no longer follows Blazor's `value`
attribute write-back - a gamepad stick adjust moves the audio level but the thumb
stays behind (Firefox propagates and masks it). When the game changes such a value
outside its own input events, also write the element's `.value` through the sync
interop.

## Studio & DAW concepts

- **Crossfade / Ramp**: In DAWs and mixing consoles, transitions between signals and automation ramps are drawn as fades/crossfades. Duack's equal-power crossfade curve preserves acoustic power across track transitions.
- **Fade up / Fade down**: Studio/broadcast verbs corresponding to track fade-in and fade-out automation.

## 9b. Minimal configuration-driven example (code-authored; copy-paste starting point)

```csharp
// 1) Playlists: null fades => CrossfadeSeconds drives the transition
var playlists = new PlaylistConfigBuilder()
    .WithPlaylist("Overworld", p => p
        .Track("overworld", "Overworld", fadeInSeconds: null, fadeOutSeconds: null)
        .Repeat(PlaylistRepeatMode.Track))
    .Build();

// 2) Mix: one knob controls every transition
var config = new AudioConfigBuilder()
    .WithCrossfadeSeconds(2.0f)   // change here to tune all transitions
    .WithContext("Overworld", 1f)
    .Build();
```

Swap the track name/context and the crossfade seconds for your game; `null` overrides are what
make the single `WithCrossfadeSeconds` knob take effect.

## 10. API quick reference

| Method | Description |
|---|---|
| `MusicManager.Play(name)` | Start a playlist (triggers crossfade immediately if different track) |
| `MusicManager.Next()` | Skip to next track in current playlist |
| `MusicManager.Stop()` | Stop playback and clear all transition state |
| `MusicManager.Update(dt)` | Advance playback by dt seconds (call per frame) |
| `MusicManager.Pulse(source, hold)` | Duck a source for its configured hold |
| `MusicManager.SetDuck(source, active)` | Hold a source ducked on/off |
| `MusicManager.ReleaseDucks()` | Immediately release all duck sources |
| `MusicManager.IsDuckReady(threshold)` | True when duck ratio ≥ threshold |
| `MusicManager.DuckRatio` | Current combined duck ratio |
| `MusicManager.GainReduction` / `Attenuation` | Current combined gain reduction (1 − DuckRatio) |
| `MusicManager.CurrentTrack` | The track that should be playing |
| `MusicManager.IsPlaying` | True while a playlist is running |
| `MusicManager.IsTransitioning` | True while a crossfade is in flight |
| `MusicManager.TransitionFromTrack` | Track being faded out (null when none) |
| `MusicManager.TransitionToTrack` | Track being faded in (null when none) |
| `MusicManager.TransitionElapsedSeconds` | Elapsed seconds in the current transition |
| `MusicManager.TransitionDurationSeconds` | Total transition length (web: both phases) |
