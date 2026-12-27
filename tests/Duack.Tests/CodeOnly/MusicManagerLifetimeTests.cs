using System.Collections.Generic;
using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Headless pin of the <see cref="MusicManager"/> lifetime surface: disposing detaches the
/// backend's <c>TrackEnded</c> feed and the playlist forwarding (a backend that outlives its
/// manager must not fire into a dead one), <c>Next()</c> starts its transition on the calling
/// frame like <c>Play</c> does, and the transition readbacks cover the stop fade.
/// </summary>
public class MusicManagerLifetimeTests
{
    /// <summary>Records every call the manager makes; can be overlap-capable or single-instance.</summary>
    private sealed class FakeMusicBackend : IMusicBackend
    {
        public FakeMusicBackend(bool supportsOverlap) => SupportsOverlap = supportsOverlap;

        public bool SupportsOverlap { get; }
        public List<(string Name, float InitialVolume, float Pitch)> Played { get; } = new();
        public List<float> ActiveVolumes { get; } = new();
        public List<float> OutgoingVolumes { get; } = new();
        public int StopOutgoingCalls { get; private set; }
        public int StopCalls { get; private set; }
        public bool IsTrackPlaying { get; private set; }
        public event EventHandler? TrackEnded;

        public void PlayTrack(string trackName, float initialVolume = 1f, float pitch = 0f)
        {
            Played.Add((trackName, initialVolume, pitch));
            IsTrackPlaying = true;
        }

        public void SetActiveVolume(float volume) => ActiveVolumes.Add(volume);
        public void SetOutgoingVolume(float volume) => OutgoingVolumes.Add(volume);
        public void StopOutgoing() => StopOutgoingCalls++;
        public void Stop() { StopCalls++; IsTrackPlaying = false; }
        public void Pause() { }
        public void Resume() { }
        public bool IsPaused => false;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public void Seek(TimeSpan position) { }
        public bool SupportsSeek => false;
        public void Update(float deltaSeconds) { }

        /// <summary>Simulates the active track reaching its end (completion detection).</summary>
        public void RaiseTrackEnded()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    private static PlaylistConfig TwoTracks(string first, string second, PlaylistRepeatMode repeat = PlaylistRepeatMode.Off) => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks =
                {
                    new PlaylistTrack { Name = first, Context = "Overworld" },
                    new PlaylistTrack { Name = second, Context = "Overworld" },
                },
                Repeat = repeat,
            },
        },
    };

    private static PlaylistConfig OneTrack(string name) => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = name, Context = "Overworld" } },
            },
        },
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dispose_stops_the_backend_from_advancing_the_playlist(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Play("main");
        manager.Update(0.016f);
        manager.Dispose();

        // The backend can still fire (it outlives the manager), but nothing answers it.
        backend.RaiseTrackEnded();

        // The dead manager must not advance the playlist or start another track.
        Assert.Single(backend.Played);
        Assert.Equal("a", manager.CurrentTrack?.Name);
    }

    [Fact]
    public void Dispose_detaches_the_playlist_forwarding()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist);
        var reported = new List<string?>();
        manager.TrackCompleted += t => reported.Add(t.Name);

        // The playlist must be RUNNING when the completion is reported: NotifyTrackCompleted
        // is a no-op on a stopped playlist, which would make this pin vacuous.
        manager.Play("main");
        manager.Update(0.016f);

        manager.Dispose();

        // The controller keeps running (disposing the manager stops nothing that outlives
        // it), so its completion still fires - but the dead manager must not forward it.
        playlist.NotifyTrackCompleted();

        Assert.Empty(reported);
    }

    [Fact]
    public void Dispose_is_idempotent()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Dispose();
        manager.Dispose();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_disposed_manager_rejects_playback_calls(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist);
        manager.Dispose();

        Assert.Throws<ObjectDisposedException>(() => manager.Play("main"));
        Assert.Throws<ObjectDisposedException>(() => manager.Next());
        Assert.Throws<ObjectDisposedException>(() => manager.Stop());
        Assert.Throws<ObjectDisposedException>(() => manager.Pause());
        Assert.Throws<ObjectDisposedException>(() => manager.Resume());
        Assert.Throws<ObjectDisposedException>(() => manager.Update(0.016f));
        Assert.Throws<ObjectDisposedException>(() => manager.Seek(TimeSpan.Zero));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Next_starts_the_transition_on_the_calling_frame(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(1f);       // steady: the first track's fade-in has completed
        manager.Next();

        // Same frame as Play's contract: the skip's transition is already running, no Update needed.
        Assert.True(manager.IsTransitioning);
        if (supportsOverlap)
        {
            Assert.Equal(2, backend.Played.Count);
            Assert.Equal("b", backend.Played[^1].Name);
        }
        else
        {
            // Single-instance backends defer the swap to the fade-out's end, but the
            // fade itself must already be running.
            Assert.Single(backend.Played);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stop_fade_reports_as_a_transition(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(1f);       // steady

        manager.Stop(0.5f);

        Assert.True(manager.IsTransitioning);
        Assert.Equal(0.5f, manager.TransitionDurationSeconds);
        Assert.Equal(0f, manager.TransitionElapsedSeconds);

        manager.Update(0.25f);
        Assert.True(manager.IsTransitioning);
        Assert.InRange(manager.TransitionElapsedSeconds, 0.24f, 0.26f);

        manager.Update(0.25f);
        Assert.False(manager.IsTransitioning);
        Assert.Equal(0f, manager.TransitionDurationSeconds);
        Assert.False(manager.IsPlaying);
    }
}
