using System;
using System.Collections.Generic;
using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Headless pin of issue #299: every MusicManager path that clears the pause flag with a new
/// playback intent (Next, Stop(fade), Play) must also release the backend, not just Resume().
/// While the backend stays paused, IsPlaying reports true with no audible output and a
/// Stop(fade) hard-cuts instead of fading.
/// </summary>
public class MusicManagerPauseIntentTests
{
    /// <summary>Records pause/resume traffic so the tests can see whether the backend was released.</summary>
    private sealed class FakeMusicBackend : IMusicBackend
    {
        public FakeMusicBackend(bool supportsOverlap) => SupportsOverlap = supportsOverlap;

        public bool SupportsOverlap { get; }
        public List<(string Name, float InitialVolume, float Pitch)> Played { get; } = new();
        public List<float> ActiveVolumes { get; } = new();
        public List<float> OutgoingVolumes { get; } = new();
        public int StopCalls { get; private set; }
        public int StopOutgoingCalls { get; private set; }
        public int PauseCalls { get; private set; }
        public int ResumeCalls { get; private set; }
        public bool IsPaused { get; private set; }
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
        public void Pause() { PauseCalls++; IsPaused = true; }
        public void Resume() { ResumeCalls++; IsPaused = false; }
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public void Seek(TimeSpan position) { }
        public bool SupportsSeek => false;
        public void Update(float deltaSeconds) { }

        public void RaiseTrackEnded()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    private static PlaylistConfig TwoTracks(string first, string second) => new()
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

    [Fact]
    public void Next_while_paused_resumes_the_backend()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Play("main");
        manager.Update(0.016f);
        manager.Pause();
        Assert.True(backend.IsPaused);

        manager.Next();

        Assert.False(manager.IsPaused);
        Assert.False(backend.IsPaused, "Next() cleared the pause flag but left the backend frozen.");
        Assert.Equal(1, backend.ResumeCalls);
    }

    [Fact]
    public void Stop_with_fade_while_paused_resumes_the_backend_so_the_fade_is_audible()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Play("main");
        manager.Update(0.016f);
        manager.Pause();
        Assert.True(backend.IsPaused);

        manager.Stop(2f);

        Assert.False(backend.IsPaused, "Stop(fade) cleared the pause flag but left the backend frozen; the fade would run against a paused backend.");
        Assert.Equal(1, backend.ResumeCalls);
        Assert.True(manager.IsPlaying);

        // The fade itself runs against a live backend and lands in a full stop.
        manager.Update(1f);
        Assert.True(backend.ActiveVolumes[^1] < 1f);
        manager.Update(1.1f);
        Assert.False(manager.IsPlaying);
        Assert.True(backend.StopCalls > 0);
    }

    [Fact]
    public void Play_while_paused_resumes_the_backend()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Play("main");
        manager.Update(0.016f);
        manager.Pause();
        Assert.True(backend.IsPaused);

        manager.Play("main");

        Assert.False(manager.IsPaused);
        // Play must release the backend itself, not lean on PlayTrack restarting the instance.
        Assert.Equal(1, backend.ResumeCalls);
        Assert.False(backend.IsPaused);
    }
}
