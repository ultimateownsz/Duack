using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// EXPERIMENT ONLY (exp/mix-state-sample-feasibility, issue #127's headless half): drives the
/// acceptance scenario the two-backend sample must express - "calm" applied, a playlist playing,
/// then <see cref="MixStateManager.TransitionTo"/> into "combat" while a music crossfade is in
/// flight - on the real <see cref="MusicManager"/> + <see cref="MixStateManager"/> wiring the
/// sample would use, with a fake backend. Uses only shipped public surface; any missing member
/// would be the recorded gap. These tests ride the experiment branch and are never merged as-is.
/// </summary>
public class MixStateSampleFeasibilityExperimentTests
{
    private sealed class FakeMusicBackend : IMusicBackend
    {
        public bool SupportsOverlap => true;
        public List<(string Name, float InitialVolume)> Played { get; } = new();
        public List<float> ActiveVolumes { get; } = new();
        public int StopOutgoingCalls { get; private set; }
        public bool IsTrackPlaying { get; private set; }
        public event EventHandler? TrackEnded { add { } remove { } }
        public void PlayTrack(string trackName, float initialVolume, float pitch)
        {
            Played.Add((trackName, initialVolume));
            IsTrackPlaying = true;
        }
        public void SetActiveVolume(float volume) => ActiveVolumes.Add(volume);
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
        public List<(string Cue, float Pitch, float Volume)> Started { get; } = new();
        public bool Play(string cueName, float pitch, float volume)
        {
            Started.Add((cueName, pitch, volume));
            return true;
        }
        public void Stop() { }
    }

    private static readonly AudioLibrary Library =
        AudioLibrary.FromFiles(new[] { "SFX/hit.wav", "Tracks/field.ogg", "Tracks/battle.ogg" });

    private static (MusicManager Music, SfxManager Sfx, MixStateManager States, FakeMusicBackend Backend) Wired()
    {
        var config = new AudioConfigBuilder()
            .WithMixState("calm", s => s.Bus("music", 1f).Bus("sfx", 0.8f))
            .WithMixState("combat", s => s.Bus("music", 0.4f).Bus("sfx", 1f))
            .Build();
        config.Music.CrossfadeSeconds = 2f;

        var backend = new FakeMusicBackend();
        var playlists = new PlaylistConfigBuilder()
            .WithPlaylist("field", p => p.Track("field", "Overworld"))
            .WithPlaylist("battle", p => p.Track("battle", "Battle"))
            .Build();
        var music = new MusicManager(backend, new MusicPlaylistController(playlists), config.Music);
        var sfx = new SfxManager(Library, new FakeSfxBackend(), music, sfxConfig: config.Sfx);
        var states = new MixStateManager(config.MixStates, music.Buses, sfx.Buses);
        return (music, sfx, states, backend);
    }

    [Fact]
    public void The_acceptance_scenario_runs_end_to_end_with_shipped_surface_only()
    {
        var (music, sfx, states, backend) = Wired();
        states.ApplyState("calm");

        // The sample's update loop: music first, then the state ease, once per frame.
        music.Play("field");
        music.Update(0.016f);
        for (var i = 0; i < 30; i++)
        {
            music.Update(0.016f);
            states.Update(0.016f);
        }

        // Mid-crossfade into the battle track, the player walks into the combat area.
        music.Play("battle");
        music.Update(0.016f);
        Assert.True(states.TransitionTo("combat", 1.5f));

        // Both systems run at once through the shared frame tick, past both ends.
        var factorRoseDuringFade = false;
        for (var i = 0; i < 300; i++)
        {
            music.Update(0.016f);
            states.Update(0.016f);
            if (states.IsTransitioning)
                factorRoseDuringFade = true;
        }

        Assert.True(factorRoseDuringFade, "the state transition must be alive during the crossfade window");
        Assert.False(states.IsTransitioning); // settled long before the tick loop ends
        Assert.Equal("combat", states.CurrentState);
        Assert.Equal(0.4f, music.Buses.StateFactorOf("music"), 4);
        Assert.True(sfx.Buses.StateFactorOf("sfx") > 0.99f);
        Assert.Equal("battle", music.CurrentTrack!.Name); // and the crossfade reached its target
        Assert.True(backend.StopOutgoingCalls > 0); // the outgoing track was retired
        Assert.True(sfx.Play("hit")); // the sfx path still works over the same mixers
    }

    [Fact]
    public void The_composed_gain_reflects_both_the_fade_and_the_state_factor()
    {
        var (music, _, states, _) = Wired();
        states.ApplyState("calm");
        music.Play("field");
        music.Update(0.016f);

        music.Play("battle");
        music.Update(0.016f);
        states.TransitionTo("combat", 1f);

        var before = music.Buses.Resolve("music").Gain;
        for (var i = 0; i < 30; i++)
        {
            music.Update(0.016f);
            states.Update(0.016f);
        }

        // 30 ticks x 16ms = 0.48s of a 1s one-pole ease toward 0.4: strictly below the calm
        // reading, strictly above the floor, and monotonic in the direction the sample's
        // on-screen readback would show. The crossfade contributes its own fade on the same
        // chain; this pin holds the state factor to its easing share.
        var after = music.Buses.Resolve("music").Gain;
        Assert.True(after < before, $"expected the composed gain to fall while easing to combat, got {before} -> {after}");
        Assert.True(after > 0.05f, $"expected a mid-ease reading, not the settled floor, got {after}");
        Assert.True(states.IsTransitioning);
    }
}
