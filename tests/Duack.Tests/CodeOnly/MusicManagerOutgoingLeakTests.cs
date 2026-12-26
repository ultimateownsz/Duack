using System;
using System.Collections.Generic;
using System.Linq;
using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins that the manager never drops a live outgoing voice on the floor (#304): a skip during
/// an in-flight crossfade and a natural track end during one (the repeat path) both stop the
/// still-fading outgoing voice before reassigning or nulling the outgoing slot, instead of
/// relying on each backend's PlayTrack to clean it up.
/// </summary>
public class MusicManagerOutgoingLeakTests
{
    /// <summary>Records every call the manager makes; overlap-capable or single-instance.</summary>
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

        /// <summary>Simulates the active track reaching its natural end mid-crossfade.</summary>
        public void RaiseTrackEnded()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    private static PlaylistConfig ThreeTracks(string first, string second, string third, PlaylistRepeatMode repeat = PlaylistRepeatMode.Off) => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks =
                {
                    new PlaylistTrack { Name = first, Context = "Overworld" },
                    new PlaylistTrack { Name = second, Context = "Overworld" },
                    new PlaylistTrack { Name = third, Context = "Overworld" },
                },
                Repeat = repeat,
            },
        },
    };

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

    [Fact]
    public void Skip_during_an_in_flight_crossfade_stops_the_still_fading_outgoing_voice()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(ThreeTracks("a", "b", "c", PlaylistRepeatMode.Playlist), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);
        manager.Next();
        manager.Update(0.016f); // crossfade a -> b in flight: "a" is still fading in the outgoing slot
        manager.Next();
        manager.Update(0.016f); // skip mid-crossfade: the outgoing slot is reassigned to "b"

        // The still-fading "a" voice must be stopped by the manager, not silently
        // overwritten and left sounding at its last volume (#304).
        Assert.Equal(1, backend.StopOutgoingCalls);
        Assert.Equal(3, backend.Played.Count);
    }

    [Fact]
    public void Natural_track_end_during_a_crossfade_on_the_repeat_path_stops_the_outgoing_voice()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b", PlaylistRepeatMode.Track), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);
        manager.Next();
        manager.Update(0.016f); // crossfade a -> b in flight: "a" still fading
        backend.RaiseTrackEnded(); // "b" reaches its natural end mid-crossfade

        // Repeat=Track keeps "b", so the manager restarts it itself - and must stop the
        // still-fading "a" before dropping the outgoing slot (#304).
        Assert.Equal(1, backend.StopOutgoingCalls);
        Assert.Equal(2, backend.Played.Count(p => p.Name == "b"));
        Assert.True(manager.IsPlaying);
    }
}
