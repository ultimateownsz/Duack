# Duack.Sample.Story.Desktop

MonoGame DesktopGL sample for Duack as a scripted Pokémon-style storyline (the same
`StoryController` from the sample's own `samples/Story/Duack.Sample.Story.Core` that the web head runs): a rectangle
walks the overworld (overworld track), gets noticed by an NPC (notice sfx), chats (dialog
sfx per line), then battles (battle-start sting, battle track) trading pitched hit cues
until one monster faints and the whole story loops back to the walk.

## Run

```
dotnet run --project samples/Story/Duack.Sample.Story.Desktop -c Release
```

## The loop (no controls)

The demo is non-interactive: the storyline auto-plays on its timers (~24–25 s per loop) with
no keyboard handling at all. Each beat is sized to outlast its cue, so every one-shot plays
out naturally instead of being clipped at the scene switch. Each cue rings on the screen it belongs to — the notice sfx
on the walk screen, the first dialog line on the notice screen, the battle-start sting on
the dialog screen (the battle track crossfading in behind it), the KO hit on the battle
screen — and every screen loads clean, with nothing bleeding in from the previous one.
Each scene switch also prints one bus readback line to the console (`master`, `music`,
`sfx` and the `ambience` bus with live gains and duck ratios). Close the window to exit.

## What it demonstrates

- **Two-directory convention with no registration**: `AudioLibrary.ScanDirectory` reads
  `Content/Audio/SFX/` (wav one-shots) and `Content/Audio/Tracks/` (ogg loops) — dropping
  a file in is all it takes to make a cue discoverable.
- **Auto-built playlists**: `AudioLibrary.BuildPlaylists` produces one looping single-track
  playlist per discovered track (scene music addressed by track name) plus the bag-shuffled
  `music` playlist over all of them.
- **`SfxManager`**: plays cues by name through `SoundEffectSfxBackend` (MonoGame) and
  automatically ducks the music (`MusicManager.Pulse`) while a cue speaks. Unknown cues and
  backend refusals never duck.
- **Pitch variation from one sound**: the marble bag of hit pitches was removed from the showcase
  (it did not read well); hits now play at natural pitch. The `MarbleBag<T>` utility itself
  remains a core feature (see `MarbleBagTests`) and is still used by the bag-shuffled `music`
  playlist. The hit cadence, HP bars, and story beats are the pure, headless-pinned
  `StoryController` in the sample's own `samples/Story/Duack.Sample.Story.Core` (pinned by
  `tests/Duack.Sample.Tests`) — the web sample runs the exact same storyline from that core.
- The top strip visualizes `MusicManager.DuckRatio` — ducking you can see.
- `MusicPlaylistController` + `MusicManager` crossfade scene switches over the
  `Duack.MonoGame` `IMusicBackend` (overlapping `SoundEffectInstance`s).
- Console logs the discovered cues, the auto-built playlist JSON, and each scene change
  together with one bus readback line (`SampleAudio.DescribeBuses`).

## Content layout

Audio comes from this sample's own Content tree (exp 16 #268): every sample owns its audio
inside its core project — `samples/<sample>/Duack.Sample.<Sample>/Content/Audio/` — so no
sample borrows another's files. This build's `Content/Audio/` is a copy of the story sample's
tree:

```
samples/Story/Duack.Sample.Story/Content/Audio/
  SFX/          battle-start.wav, dialog.wav, hit.wav, notice-video-game-sfx.wav
  Tracks/       battle.ogg, hospital.ogg, overworld.ogg
  _masters/     (gitignored) WAV masters for the Tracks songs
```

Drop your own files into that tree (`SFX/` for wav one-shots, `Tracks/` for ogg loops), tag
and regenerate with
`dotnet run --project tools/DuackCli -- scan samples/Story/Duack.Sample.Story/Content/Audio`,
and every head — desktop and web — picks them up on the next build.

The shipped OGGs are regenerated from the gitignored masters with:

```
dotnet run --project tools/DuackCli -- convert samples/Story/Duack.Sample.Story/Content/Audio/_masters samples/Story/Duack.Sample.Story/Content/Audio/Tracks --all
```

To keep scene tracks at equal loudness (so crossfades don't jump in volume), normalize the
masters first:

```
dotnet run --project tools/DuackCli -- normalize samples/Story/Duack.Sample.Story.Desktop/Content/Audio/_masters samples/Story/Duack.Sample.Story.Desktop/Content/Audio/_masters_normalized
dotnet run --project tools/DuackCli -- convert samples/Story/Duack.Sample.Story.Desktop/Content/Audio/_masters_normalized samples/Story/Duack.Sample.Story.Desktop/Content/Audio/Tracks --all
```

(or run `tools/NormalizeSampleAudio.ps1` to do both steps).

To swap in real audio, drop your files into `SFX/` (small wav one-shots) and `Tracks/`
(ogg loops) and see `samples/AUDIO_ATTRIBUTIONS.md`. The web counterpart is
`samples/Story/Duack.Sample.Story.Web`.

