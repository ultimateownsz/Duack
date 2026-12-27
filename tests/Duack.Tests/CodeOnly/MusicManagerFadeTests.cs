using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins the fade-in / fade-out support on <see cref="MusicManager"/> (music playback fades).
/// The adapters stay thin: these behaviors are verified against the fake backend.
/// </summary>
public class MusicManagerFadeTests
{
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
            PlaySeekOrder.Add("play");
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
    public List<TimeSpan> Seeks { get; } = new();
    public List<string> PlaySeekOrder { get; } = new();
    public void Seek(TimeSpan position) { Seeks.Add(position); PlaySeekOrder.Add("seek"); }
    public bool SupportsSeek { get; set; }
        public void Update(float deltaSeconds) { }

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

    private static PlaylistConfig OneTrack(string name, PlaylistRepeatMode repeat = PlaylistRepeatMode.Off) => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = name, Context = "Overworld" } },
                Repeat = repeat,
            },
        },
    };

    private static PlaylistConfig OneTrackWithFade(string name, float? fadeIn = null, float? fadeOut = null, PlaylistRepeatMode repeat = PlaylistRepeatMode.Off) => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = name, Context = "Overworld", FadeInSeconds = fadeIn, FadeOutSeconds = fadeOut } },
                Repeat = repeat,
            },
        },
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stop_with_fade_out_ramps_down_and_stops_after_the_duration(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);

        manager.Stop(0.5f);

        // Not stopped immediately: the fade runs first.
        Assert.True(manager.IsPlaying);
        Assert.Equal(0, backend.StopCalls);

        manager.Update(0.25f);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        Assert.Equal(0, backend.StopCalls);

        manager.Update(0.30f);
        Assert.False(manager.IsPlaying);
        Assert.True(backend.StopCalls > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stop_fade_ramps_the_active_track_equal_power_at_the_midpoint(bool supportsOverlap)
    {
        // The stop fade must follow the same equal-power curve as the crossfade
        // (In^2 + Out^2 == 1), not a linear ramp (#301): at half progress the
        // active gain sits at 1/sqrt(2) (~0.707), not 0.5.
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);

        manager.Stop(0.5f);
        manager.Update(0.25f);          // exactly half of the 0.5s stop fade

        Assert.Equal(0.7071f, backend.ActiveVolumes.Last(), 3);
    }

    [Fact]
    public void Stop_fade_mid_crossfade_uses_equal_power_for_both_ramps()
    {
        // Stopping while a crossfade is in flight fades the active and outgoing
        // tracks on the SAME curve (#301): at half of the stop fade both gains sit
        // at 1/sqrt(2) (~0.707) and the total acoustic power stays constant.
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["main"] = new PlaylistDefinition
                {
                    Tracks =
                    {
                        new PlaylistTrack { Name = "a", Context = "Overworld" },
                        new PlaylistTrack { Name = "b", Context = "Overworld" },
                    },
                },
            },
        };
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 4f });

        manager.Play("main");
        manager.Update(4.5f);           // the first fade-in settles

        manager.Next();
        manager.Update(2.0f);           // mid-crossfade

        manager.Stop(1f);
        manager.Update(0.5f);           // exactly half of the 1s stop fade

        Assert.Equal(0.7071f, backend.ActiveVolumes.Last(), 3);
        Assert.Equal(0.7071f, backend.OutgoingVolumes.Last(), 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Play_with_fade_in_starts_the_first_track_at_silence_and_ramps_up(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main", fadeInSeconds: 0.5f);
        manager.Update(0.016f);

        Assert.Equal("solo", backend.Played.Single().Name);
        Assert.Equal(0f, backend.Played.Single().InitialVolume);
        Assert.True(backend.ActiveVolumes.Last() < 1f);

        manager.Update(1f);
        Assert.Equal(1f, backend.ActiveVolumes.Last(), 3);
    }

    [Fact]
    public void Stop_without_fade_out_stops_immediately()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist);

        manager.Play("main");
        manager.Update(0.016f);

        manager.Stop();

        Assert.False(manager.IsPlaying);
        Assert.True(backend.StopCalls > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Play_fade_in_duration_controls_the_ramp(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main", fadeInSeconds: 0.25f);
        manager.Update(0.016f);

        manager.Update(0.1f);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        Assert.True(backend.ActiveVolumes.Last() > 0f);

        manager.Update(0.2f);
        Assert.Equal(1f, backend.ActiveVolumes.Last(), 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Per_track_fade_in_duration_controls_the_first_play_ramp(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrackWithFade("solo", fadeIn: 0.25f), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);

        manager.Update(0.1f);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        Assert.True(backend.ActiveVolumes.Last() > 0f);

        manager.Update(0.2f);
        Assert.Equal(1f, backend.ActiveVolumes.Last(), 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Per_track_fade_out_duration_controls_stop(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrackWithFade("solo", fadeOut: 0.25f), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);

        manager.Stop();
        Assert.True(manager.IsPlaying);
        Assert.Equal(0, backend.StopCalls);

        manager.Update(0.1f);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        Assert.Equal(0, backend.StopCalls);

        manager.Update(0.2f);
        Assert.False(manager.IsPlaying);
        Assert.True(backend.StopCalls > 0);
    }

    [Fact]
    public void Overlap_transition_fades_out_the_prior_track_faster_than_it_fades_in_the_new_one()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);
        manager.Next();
        manager.Update(0.016f);

        // The prior (outgoing) track is already silent while the incoming track is still fading in.
        manager.Update(0.25f);
        Assert.True(backend.OutgoingVolumes.Count > 0);
        Assert.Equal(0f, backend.OutgoingVolumes.Last(), 3);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        Assert.True(backend.ActiveVolumes.Last() > 0f);
    }

    [Fact]
    public void Sequenced_transition_switches_to_the_new_track_before_the_fade_in_completes()
    {
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var playlist = new MusicPlaylistController(TwoTracks("a", "b"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(0.016f);
        manager.Next();
        manager.Update(0.6f);

        Assert.Equal(2, backend.Played.Count);
        Assert.Equal("b", backend.Played[^1].Name);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
    }

    [Fact]
    public void Per_track_fade_durations_are_carried_on_the_track()
    {
        var track = new PlaylistTrack { Name = "solo", Context = "Overworld", FadeInSeconds = 1.25f, FadeOutSeconds = 0.75f };
        Assert.Equal(1.25f, track.FadeInSeconds);
        Assert.Equal(0.75f, track.FadeOutSeconds);
    }

    [Fact]
    public void PlaylistConfigBuilder_Track_accepts_fade_durations()
    {
        var builder = new PlaylistConfigBuilder();
        builder.WithPlaylist("main", p => p.Track("solo", "Overworld", fadeInSeconds: 1.0f, fadeOutSeconds: 0.5f));
        var config = builder.Build();
        var track = config.Playlists["main"].Tracks.Single();
        Assert.Equal(1.0f, track.FadeInSeconds);
        Assert.Equal(0.5f, track.FadeOutSeconds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Call_level_fade_in_overrides_the_track_fade_in(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrackWithFade("a", fadeIn: 0.4f));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main", fadeInSeconds: 0.8f);

        Assert.True(manager.IsTransitioning);
        Assert.Equal(0.8f, manager.TransitionDurationSeconds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Track_fade_in_applies_when_the_call_omits_a_fade(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var playlist = new MusicPlaylistController(OneTrackWithFade("a", fadeIn: 0.4f));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");

        Assert.True(manager.IsTransitioning);
        Assert.Equal(0.4f, manager.TransitionDurationSeconds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_call_fade_never_leaks_into_a_later_transition(bool supportsOverlap)
    {
        var backend = new FakeMusicBackend(supportsOverlap);
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["main"] = new PlaylistDefinition
                {
                    Tracks =
                    {
                        new PlaylistTrack { Name = "a", Context = "Overworld" },
                        new PlaylistTrack { Name = "b", Context = "Overworld" },
                    },
                },
            },
        };
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 0.5f });

        manager.Play("main");
        manager.Update(0.016f);
        manager.Play("main", fadeInSeconds: 1.0f);   // same track: the request is a no-op

        manager.Next();                               // the next transition must not see the 1.0f
        manager.Update(0f);

        Assert.True(manager.IsTransitioning);
        // Web splits the 0.5s crossfade into 0.25s out + 0.25s in, so the total is 0.5s on
        // both backends; the stale 1.0f call fade would have reported 1.0s / 1.5s instead.
        Assert.Equal(0.5f, manager.TransitionDurationSeconds);
    }

    [Fact]
    public void Same_track_play_with_fade_in_restarts_the_track_at_silence_for_the_requested_duration()
    {
        // Issue #300: a same-track Play on an overlap backend never reaches BeginTransition,
        // and the trailing block used to flip crossfade state without a duration or a restart -
        // the playing track then snapped from full volume toward zero on the next Update
        // against a stale duration. The fade-in must instead restart the track at silence and
        // fade it in over the requested duration.
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(3f);                            // steady at full volume
        Assert.Equal(1f, backend.ActiveVolumes.Last(), 3);

        var playsBefore = backend.Played.Count;
        manager.Play("main", fadeInSeconds: 2f);       // same track: restart with a fade-in

        // The restart itself: the same-track play re-plays the track instead of leaving the
        // playing instance untouched (without this pin the assertions below pass on the
        // pre-fix code against the initial play).
        Assert.Equal(playsBefore + 1, backend.Played.Count);

        // The fade lasts the requested duration, not the stale config crossfade.
        Assert.True(manager.IsTransitioning);
        Assert.Equal(2f, manager.TransitionDurationSeconds);

        // The track restarts at silence; the old full-volume copy does not keep playing under it.
        var restart = backend.Played.Last();
        Assert.Equal("solo", restart.Name);
        Assert.Equal(0f, restart.InitialVolume);
        Assert.True(backend.StopOutgoingCalls > 0);

        // The fade rises along the curve and settles at full volume after the requested duration.
        manager.Update(0.016f);
        Assert.True(backend.ActiveVolumes.Last() < 1f);
        manager.Update(2f);
        Assert.Equal(1f, backend.ActiveVolumes.Last(), 3);
        Assert.False(manager.IsTransitioning);
    }

    [Fact]
    public void Same_track_play_with_fade_in_seeks_the_restarted_track_to_the_resume_position()
    {
        // The restart must not discard the resume position: the fade rises from the seeked
        // spot, so the seek has to land on the new instance after the restart PlayTrack.
        var backend = new FakeMusicBackend(supportsOverlap: true) { SupportsSeek = true };
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(3f);                            // steady

        manager.Play("main", startPosition: TimeSpan.FromSeconds(30), fadeInSeconds: 2f);

        Assert.True(manager.IsTransitioning);
        Assert.Equal(TimeSpan.FromSeconds(30), backend.Seeks.Last());
        Assert.True(
            backend.PlaySeekOrder.LastIndexOf("play") < backend.PlaySeekOrder.LastIndexOf("seek"),
            "the resume seek must land after the restart PlayTrack, not before it");
    }

    [Fact]
    public void Same_track_play_without_a_fade_is_a_no_op_transition_wise()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var playlist = new MusicPlaylistController(OneTrack("solo"), new Random(1));
        var manager = new MusicManager(backend, playlist, new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("main");
        manager.Update(3f);
        var playsBefore = backend.Played.Count;

        manager.Play("main");

        Assert.False(manager.IsTransitioning);
        Assert.Equal(0f, manager.TransitionDurationSeconds);
        Assert.Equal(playsBefore, backend.Played.Count);
    }

    [Fact]
    public void Overlap_switch_crossfades_equal_power_at_the_midpoint()
    {
        // The skill's documented overlap contract: both volumes follow the equal-power
        // curve, so at half progress both gains sit at 1/sqrt(2) (~0.707) and the total
        // acoustic power stays constant. Authored fades like the crossfade sample applies
        // them: the outgoing fade spans the transition instead of the 0.2s fast-fade
        // default (see the sample tests).
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["main"] = new PlaylistDefinition
                {
                    Tracks =
                    {
                        new PlaylistTrack { Name = "a", Context = "Overworld", FadeOutSeconds = 4f },
                        new PlaylistTrack { Name = "b", Context = "Overworld", FadeOutSeconds = 4f },
                    },
                },
            },
        };
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 4f });

        manager.Play("main");
        manager.Update(4.5f);            // the first fade-in settles

        manager.Next();                  // overlap switch mid-playlist
        manager.Update(2.0f);           // exactly half of the 4s crossfade

        Assert.True(manager.IsTransitioning);
        Assert.Equal(0.7071f, backend.ActiveVolumes[^1], 3);
        Assert.Equal(0.7071f, backend.OutgoingVolumes[^1], 3);
    }

    [Fact]
    public void Overlap_playlist_switch_fades_the_outgoing_track_instead_of_cutting_it()
    {
        // Dogfooded in monsterprojectweb (hospital -> overworld, heard as an abrupt stop): the
        // overlap path of BeginTransition never assigned _fadeOutDuration, and the track-ended
        // loop-restart path leaves it at 0 - which UpdateOverlapCrossfade reads as
        // "outProgress = 1", zeroing the outgoing track's volume on the first frame (an audible
        // cut instead of a crossfade). A Repeat.Track playlist restarts constantly, so a context
        // switch away from it almost always hit the zeroed state. Desktop (the only overlap
        // backend) never faded an outgoing track after a loop restart; the sequenced web path
        // assigns _fadeOutDuration itself and was unaffected. The outgoing fade is deliberately
        // FAST (0.2s, see the FasterThanItFadesIn pin) - one frame in, it must still be near
        // full volume.
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["first"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "a", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
                ["second"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "b", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
            },
        };
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(0.016f);
        backend.RaiseTrackEnded();   // the Repeat.Track loop restarts the track and leaves
        manager.Update(0.016f);      // _fadeOutDuration at 0 - the state a long-running playlist
                                     // is almost always in when the player leaves it
        manager.Play("second");      // overlap switch: the outgoing track must ease, not cut
        manager.Update(0.016f);      // one frame in: the fast fade (0.2s) has only just started

        Assert.True(manager.IsTransitioning);
        Assert.True(
            backend.OutgoingVolumes[^1] > 0.9f,
            $"the outgoing track must still be near full volume one frame into its fast fade, " +
            $"was {backend.OutgoingVolumes[^1]}");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stop_mid_crossfade_ends_the_transition_immediately(bool supportsOverlap)
    {
        // Dogfooded in the crossfade sample: Stop pressed mid-crossfade must freeze the
        // transition telemetry at that intersection - the meter kept running to completion.
        var backend = new FakeMusicBackend(supportsOverlap);
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["first"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "a", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
                ["second"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "b", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
            },
        };
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 1f });

        manager.Play("first");
        manager.Update(2f);           // steady
        manager.Play("second");       // crossfade begins
        manager.Update(0.3f);         // mid-transition
        Assert.True(manager.IsTransitioning);

        manager.Stop();

        Assert.False(manager.IsTransitioning);
        Assert.Equal(0f, manager.TransitionElapsedSeconds);
        Assert.Equal(0f, manager.TransitionDurationSeconds);

        // It stays ended: no phase keeps advancing and no pending swap fires afterwards.
        manager.Update(0.5f);
        manager.Update(0.5f);
        manager.Update(0.5f);
        Assert.False(manager.IsTransitioning);
        Assert.False(backend.IsTrackPlaying);
        Assert.False(manager.IsPlaying);
    }

    [Fact]
    public void Stop_mid_sequenced_fadeout_never_swaps_to_the_pending_track()
    {
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var config = new PlaylistConfig
        {
            Playlists =
            {
                ["first"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "a", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
                ["second"] = new PlaylistDefinition
                {
                    Tracks = { new PlaylistTrack { Name = "b", Context = "Overworld" } },
                    Repeat = PlaylistRepeatMode.Track,
                },
            },
        };
        var manager = new MusicManager(backend, new MusicPlaylistController(config), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(3f);           // steady
        manager.Play("second");       // sequenced: fade-out 1s, the swap waits for it
        manager.Update(0.4f);         // mid fade-out; the pending track has not started
        Assert.Equal("a", Assert.Single(backend.Played).Name);

        manager.Stop();
        manager.Update(1f);           // the fade-out would have completed here
        manager.Update(1f);

        // The pending track must never start: the stop retired the whole transition.
        Assert.Equal("a", Assert.Single(backend.Played).Name);
        Assert.False(manager.IsTransitioning);
        Assert.False(backend.IsTrackPlaying);
    }

    private static PlaylistConfig TwoSingleTrackPlaylists() => new()
    {
        Playlists =
        {
            ["first"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = "a", Context = "Overworld" } },
                Repeat = PlaylistRepeatMode.Track,
            },
            ["second"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = "b", Context = "Overworld" } },
                Repeat = PlaylistRepeatMode.Track,
            },
        },
    };

    [Fact]
    public void Natural_end_of_the_outgoing_track_during_a_pending_skip_keeps_the_skip()
    {
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoSingleTrackPlaylists()), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(0.016f);
        manager.Play("second");

        backend.RaiseTrackEnded();

        manager.Update(1f);
        manager.Update(2f);

        Assert.Equal(new[] { "a", "b" }, backend.Played.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void Pause_mid_crossfade_freezes_the_transition()
    {
        // Dogfooded in the crossfade sample: pausing mid-crossfade kept the sequencer running -
        // the meter kept advancing and the swap fired while nothing was audible. Pause freezes
        // the whole playback state machine: the fade holds at the pause intersection.
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoSingleTrackPlaylists()), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(3f);           // steady
        manager.Play("second");       // sequenced: fade-out 1s -> swap -> fade-in 1s
        manager.Update(0.4f);         // mid fade-out
        Assert.True(manager.IsTransitioning);

        manager.Pause();
        var elapsedAtPause = manager.TransitionElapsedSeconds;

        manager.Update(0.5f);
        manager.Update(0.5f);
        manager.Update(0.5f);         // the fade-out would have completed here

        Assert.True(manager.IsTransitioning);                        // frozen, not finished
        Assert.Equal(elapsedAtPause, manager.TransitionElapsedSeconds); // holds at the intersection
        Assert.Equal("a", Assert.Single(backend.Played).Name);       // no swap while paused
        Assert.True(manager.IsPaused);
    }

    [Fact]
    public void Resume_mid_crossfade_continues_the_frozen_fade()
    {
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoSingleTrackPlaylists()), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(3f);
        manager.Play("second");
        manager.Update(0.4f);
        manager.Pause();
        manager.Update(0.5f);
        manager.Update(0.5f);

        manager.Resume();

        // The frozen fade-out was at 0.4s of 1s: the first tick resumes it (0.9s), the second
        // completes it and fires the swap.
        manager.Update(0.5f);
        manager.Update(0.5f);
        Assert.Contains(backend.Played, p => p.Name == "b");         // the swap fires on resume
        Assert.True(manager.IsTransitioning);                        // now fading "b" in

        manager.Update(1.5f);
        Assert.False(manager.IsTransitioning);                       // steady again
        Assert.False(manager.IsPaused);
    }

    [Fact]
    public void Pause_mid_crossfade_on_overlap_freezes_the_fade_volumes()
    {
        var backend = new FakeMusicBackend(supportsOverlap: true);
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoSingleTrackPlaylists()), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(3f);
        manager.Play("second");
        manager.Update(0.4f);         // mid overlap crossfade
        Assert.True(manager.IsTransitioning);

        manager.Pause();
        var activeWrites = backend.ActiveVolumes.Count;
        var outgoingWrites = backend.OutgoingVolumes.Count;

        manager.Update(0.5f);
        manager.Update(0.5f);

        // No fade writes while paused: the outgoing track must not keep fading audibly
        // behind a paused active one.
        Assert.Equal(activeWrites, backend.ActiveVolumes.Count);
        Assert.Equal(outgoingWrites, backend.OutgoingVolumes.Count);
        Assert.True(manager.IsTransitioning);
    }

    [Fact]
    public void Stop_while_paused_resets_the_pause_state()
    {
        var backend = new FakeMusicBackend(supportsOverlap: false);
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoSingleTrackPlaylists()), new MusicConfig { CrossfadeSeconds = 2f });

        manager.Play("first");
        manager.Update(3f);
        manager.Pause();
        Assert.True(manager.IsPaused);

        manager.Stop();

        Assert.False(manager.IsPaused);
        Assert.False(manager.IsPlaying);
        Assert.False(manager.IsTransitioning);
    }
}
