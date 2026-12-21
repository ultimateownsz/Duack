using Duack;
using Duack.Sample.Core;
using Duack.Sample.Story.Core;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the shared mix-state scenario both story demos ride (#127's acceptance shape): the demo
/// mix authors "calm" and "combat" states over the unified bus table, and
/// <see cref="MixStateController"/> drives them from the story - the overworld scenes hold
/// "calm", the battle entry eases into "combat" while the battle-track crossfade plays, and the
/// eased factor is live in the composed gain. Engine-free, so both heads provably play the same
/// mix (the same contract as <see cref="SampleAudioTests"/>).
/// </summary>
public class MixStateControllerTests
{
    private sealed class FakeMusicBackend : IMusicBackend
    {
        public bool SupportsOverlap => true;
        public int StopOutgoingCalls { get; private set; }
        public bool IsTrackPlaying { get; private set; }
        public event EventHandler? TrackEnded { add { } remove { } }
        public void PlayTrack(string trackName, float initialVolume, float pitch) => IsTrackPlaying = true;
        public void SetActiveVolume(float volume) { }
        public void SetOutgoingVolume(float volume) { }
        public void StopOutgoing() => StopOutgoingCalls++;
        public void Stop() => IsTrackPlaying = false;
        public void Update(float deltaSeconds) { }
        public bool IsPaused => false;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public bool SupportsSeek => false;
        public void Seek(TimeSpan position) { }
        public void Pause() { }
        public void Resume() { }
    }

    private sealed class FakeSfxBackend : ISfxBackend
    {
        public bool Play(string cueName, float pitch, float volume) => true;
        public void Stop() { }
    }

    private static readonly AudioLibrary Library = AudioLibrary.FromFiles(new[]
    {
        "SFX/hit.wav",
        "Tracks/overworld.ogg",
        "Tracks/battle.ogg",
    });

    private static (MusicManager Music, SfxManager Sfx, MixStateController Controller) Wired()
    {
        var config = SampleAudio.BuildConfig();
        var playlists = SampleAudio.BuildPlaylists(Library);
        var music = new MusicManager(
            new FakeMusicBackend(),
            new MusicPlaylistController(playlists),
            config.Music,
            masterVolume: config.Buses[BusNames.Master].Volume);
        var sfx = new SfxManager(
            Library,
            new FakeSfxBackend(),
            music,
            sfxConfig: config.Sfx);
        var controller = new MixStateController(config, music, sfx);
        return (music, sfx, controller);
    }

    [Fact]
    public void BuildConfig_authors_the_calm_and_combat_states_over_the_unified_table()
    {
        var config = SampleAudio.BuildConfig();

        Assert.Equal(2, config.MixStates.Count);
        // Calm is the identity baseline: every factor 1, so the field's cues stay at their
        // authored loudness (a dimmed ambience factor buried the notice cue under its own duck).
        Assert.Equal(1f, config.MixStates["calm"].Buses["music"]);
        Assert.Equal(1f, config.MixStates["calm"].Buses[BusNames.Sfx]);
        Assert.Equal(1f, config.MixStates["calm"].Buses[SampleAudio.AmbienceBus]);
        Assert.Equal(0.4f, config.MixStates["combat"].Buses["music"]);
        Assert.Equal(1f, config.MixStates["combat"].Buses[BusNames.Sfx]);
        Assert.Equal(1f, config.MixStates["combat"].Buses[SampleAudio.AmbienceBus]);
    }

    [Fact]
    public void The_calm_baseline_applies_instantly()
    {
        var (_, sfx, controller) = Wired();

        controller.ApplyCalm();

        Assert.Equal("calm", controller.CurrentState);
        Assert.False(controller.IsTransitioning);
        Assert.Equal(1f, sfx.Buses.StateFactorOf("music"), 4);
        Assert.Equal(1f, sfx.Buses.StateFactorOf(BusNames.Sfx), 4);
        Assert.Equal(1f, sfx.Buses.StateFactorOf(SampleAudio.AmbienceBus), 4);
    }

    [Fact]
    public void Battle_scenes_ease_into_combat_while_overworld_scenes_hold_calm()
    {
        var (_, _, controller) = Wired();
        controller.ApplyCalm(); // the demos' baseline, applied in both heads' Initialize

        controller.OnScene(StoryScene.BattleIntro);

        Assert.True(controller.IsTransitioning);
        Assert.Equal("combat", controller.TargetState); // mid-transition the target names the state
        Assert.Null(controller.CurrentState); // the core reads the settled state as null mid-ease

        for (var i = 0; i < 500; i++)
            controller.Update(0.016f);

        Assert.False(controller.IsTransitioning);
        Assert.Equal("combat", controller.CurrentState);

        controller.OnScene(StoryScene.Walk);

        Assert.False(controller.IsTransitioning);
        Assert.Equal("calm", controller.CurrentState);
    }

    [Fact]
    public void The_transition_is_alive_during_a_crossfade_and_the_gain_reflects_the_state_factor()
    {
        var (music, _, controller) = Wired();
        controller.ApplyCalm();
        music.Play(StoryController.OverworldPlaylist);
        music.Update(0.016f);

        // The battle entry: the track switch starts a crossfade, and the eased transition runs
        // through the same window - the acceptance scenario, exactly as the story drives it.
        music.Play(StoryController.BattlePlaylist);
        music.Update(0.016f);
        controller.OnScene(StoryScene.BattleIntro);

        var before = music.Buses.Resolve("music").Gain;
        var aliveDuringFade = false;
        for (var i = 0; i < 30; i++)
        {
            music.Update(0.016f);
            controller.Update(0.016f);
            if (controller.IsTransitioning)
                aliveDuringFade = true;
        }

        var midEase = music.Buses.Resolve("music").Gain;

        Assert.True(aliveDuringFade, "the state transition must be alive during the crossfade window");
        Assert.True(midEase < before, $"expected the composed gain to fall while easing to combat, got {before} -> {midEase}");
        Assert.True(midEase > 0.05f, $"expected a mid-ease reading, not the settled floor, got {midEase}");

        for (var i = 0; i < 500; i++)
        {
            music.Update(0.016f);
            controller.Update(0.016f);
        }

        Assert.Equal("combat", controller.CurrentState);
        Assert.Equal(0.4f, music.Buses.StateFactorOf("music"), 4);
        Assert.Equal(StoryController.BattlePlaylist, music.CurrentTrack!.Name); // the crossfade completed too
    }

    [Fact]
    public void Describe_names_the_state_and_both_bus_readbacks()
    {
        var (_, _, controller) = Wired();
        controller.ApplyCalm();

        var line = controller.Describe();

        Assert.Contains("state=calm", line);
        Assert.Contains("easing=False", line);
        Assert.Contains("sfx: gain=", line);
        Assert.Contains("ambience: gain=", line);
    }
}
