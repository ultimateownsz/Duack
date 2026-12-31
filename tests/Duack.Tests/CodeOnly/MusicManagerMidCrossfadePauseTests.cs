using System;
using System.Collections.Generic;
using Duack;
using Xunit;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Headless pin of issue #366: pausing mid-crossfade and resuming must hand back the SWITCHED
/// track continuing from its pause point, with no stale voice from the pre-switch track. The
/// repro is the crossfade sample's transport: track A playing, select track C (a crossfade
/// starts), Pause, Resume. The fake backend models the web adapter's observable contract on
/// the platform player: a single voice (SupportsOverlap false), a seekable position clock
/// frozen while paused and zeroed by Stop, and IsTrackPlaying true from PlayTrack until a
/// pause or stop (the facade reports Playing through the new track's load window).
/// </summary>
public class MusicManagerMidCrossfadePauseTests
{
    private sealed class SingleVoiceSequencedBackend : IMusicBackend
    {
        public bool SupportsOverlap => false;
        public bool SupportsSeek => true;

        public List<string> PlayCalls { get; } = new();
        public int StopCalls { get; private set; }
        public int PauseCalls { get; private set; }
        public int ResumeCalls { get; private set; }
        public string? ActiveTrack { get; private set; }
        public TimeSpan Position { get; private set; }
        public TimeSpan Duration => TimeSpan.FromMinutes(3);
        public bool IsTrackPlaying { get; private set; }
        public bool IsPaused { get; private set; }

        public event EventHandler? TrackEnded;

        public void PlayTrack(string trackName, float initialVolume = 1f, float pitch = 0f)
        {
            PlayCalls.Add(trackName);
            ActiveTrack = trackName;
            Position = TimeSpan.Zero;
            IsTrackPlaying = true;
            IsPaused = false;
        }

        public void SetActiveVolume(float volume) { }
        public void SetOutgoingVolume(float volume) { }
        public void StopOutgoing() { }

        public void Stop()
        {
            StopCalls++;
            ActiveTrack = null;
            Position = TimeSpan.Zero;
            IsTrackPlaying = false;
            IsPaused = false;
        }

        public void Pause()
        {
            PauseCalls++;
            IsPaused = true;
        }

        public void Resume()
        {
            ResumeCalls++;
            IsPaused = false;
        }

        public void Seek(TimeSpan position) => Position = position;

        public void Update(float deltaSeconds)
        {
            if (IsTrackPlaying && !IsPaused)
                Position += TimeSpan.FromSeconds(deltaSeconds);
        }

        /// <summary>Simulates the platform reporting the current track's natural end.</summary>
        public void RaiseNaturalEnd()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    private static void Tick(MusicManager manager, float seconds, float step = 0.016f)
    {
        var remaining = seconds;
        while (remaining > 0f)
        {
            var dt = MathF.Min(step, remaining);
            manager.Update(dt);
            remaining -= dt;
        }
    }

    /// <summary>One single-track Repeat=Track playlist per track, exactly as the crossfade
    /// sample auto-builds them: selecting a track is manager.Play(trackName).</summary>
    private static PlaylistConfig TwoSingleTrackPlaylists(string first, string second) => new()
    {
        Playlists =
        {
            [first] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.Track,
                Tracks = { new PlaylistTrack { Name = first, Context = first } },
            },
            [second] = new PlaylistDefinition
            {
                Repeat = PlaylistRepeatMode.Track,
                Tracks = { new PlaylistTrack { Name = second, Context = second } },
            },
        },
    };

    [Fact]
    public void Pause_during_the_outgoing_fade_then_resume_swaps_to_the_new_track_from_its_top()
    {
        var backend = new SingleVoiceSequencedBackend();
        var playlist = new MusicPlaylistController(TwoSingleTrackPlaylists("a", "c"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("a");
        Tick(manager, 10f);
        Assert.True(backend.Position > TimeSpan.FromSeconds(9));

        // Select the second track: the sequencer fades "a" out over 0.5s before swapping.
        manager.Play("c");
        Tick(manager, 0.25f);

        manager.Pause();
        Assert.True(manager.IsPaused);
        Assert.True(backend.IsPaused);

        // While paused the whole machine holds: the position freezes at the pause point and
        // the swap does not fire.
        var pausedAt = backend.Position;
        Tick(manager, 0.4f);
        Assert.Equal(pausedAt, backend.Position);
        Assert.Equal(new[] { "a" }, backend.PlayCalls);

        manager.Resume();

        // The remaining fade-out (~0.25s) completes and the swap fires: the SWITCHED track
        // becomes the single voice, starting from its top.
        Tick(manager, 0.35f);
        Assert.Equal(new[] { "a", "c" }, backend.PlayCalls);
        Assert.Equal("c", backend.ActiveTrack);
        Assert.False(backend.IsPaused, "the swap left the single voice paused.");
        Assert.True(backend.Position < TimeSpan.FromSeconds(0.2),
            $"the swapped track resumed at a stale position {backend.Position} instead of its top.");

        // The new track keeps playing; no stale pre-switch voice returns and no restart churn.
        Tick(manager, 1f);
        Assert.Equal(new[] { "a", "c" }, backend.PlayCalls);
        Assert.True(backend.Position > TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Pause_after_the_swap_then_resume_continues_the_switched_track_from_its_pause_point()
    {
        var backend = new SingleVoiceSequencedBackend();
        var playlist = new MusicPlaylistController(TwoSingleTrackPlaylists("a", "c"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("a");
        Tick(manager, 10f);

        // Cross past the fade-out: the swap fires and "c" is the single voice, fading in.
        manager.Play("c");
        Tick(manager, 0.6f);
        Assert.Equal(new[] { "a", "c" }, backend.PlayCalls);

        // Pause DURING the switched track's fade-in: it must hold its position...
        manager.Pause();
        var pausedAt = backend.Position;
        Assert.True(pausedAt > TimeSpan.Zero);
        Tick(manager, 0.5f);
        Assert.Equal(pausedAt, backend.Position);

        // ...and Resume must continue THAT track from the paused spot, not loop or restart.
        manager.Resume();
        Assert.False(backend.IsPaused);
        Tick(manager, 1f);
        Assert.True(backend.Position >= pausedAt + TimeSpan.FromSeconds(0.9),
            $"the switched track resumed at {backend.Position} instead of continuing from {pausedAt}.");
        Assert.Equal(new[] { "a", "c" }, backend.PlayCalls);
    }
}
