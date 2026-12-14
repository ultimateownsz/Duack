using System;
using Duack.KNI;

namespace Duack.Adapters.Tests;

public class MediaPlayerMusicBackendTests
{
    private const float Settle = 0.25f;

    private static (MediaPlayerMusicBackend backend, FakeMediaPlayerHost host) Create() =>
        Create(new FakeMediaPlayerHost());

    private static (MediaPlayerMusicBackend backend, FakeMediaPlayerHost host) Create(FakeMediaPlayerHost host) =>
        (new MediaPlayerMusicBackend(host, settleSeconds: Settle), host);

    private static void DrainSettle(MediaPlayerMusicBackend backend) => backend.Update(Settle);

    [Fact]
    public void SupportsOverlap_IsFalse()
    {
        var (backend, _) = Create();
        Assert.False(backend.SupportsOverlap);
    }

    [Fact]
    public void PlayTrack_PlaysNonRepeatingAtRequestedVolume_AndResolvesOggUri()
    {
        var (backend, host) = Create();

        backend.PlayTrack("overworld", 0.3f, 0.5f);

        Assert.Equal("Content/Audio/overworld.ogg", host.LastUri);
        Assert.False(host.IsRepeating);
        Assert.Equal(0.3f, host.Volume, 3);
        Assert.True(backend.IsTrackPlaying);
    }

    [Fact]
    public void PlayTrack_PlayThrows_StaysSilentAndDoesNotReportEnd()
    {
        var host = new FakeMediaPlayerHost { ThrowOnPlay = new InvalidOperationException("missing file") };
        var (backend, _) = Create(host);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        backend.PlayTrack("overworld", 0.3f, 0f);

        Assert.False(backend.IsTrackPlaying);
        DrainSettle(backend);
        Assert.Equal(0, ended);
    }

    [Fact]
    public void SetActiveVolume_WritesHostVolume()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0f, 0f);

        backend.SetActiveVolume(0.8f);

        Assert.Equal(0.8f, host.Volume, 3);
    }

    [Fact]
    public void SetOutgoingVolume_And_StopOutgoing_AreNoOps()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.SetOutgoingVolume(0f);
        backend.StopOutgoing();

        Assert.Equal(0.5f, host.Volume, 3);
        Assert.Equal(0, host.StopCount);
    }

    [Fact]
    public void NaturalEnd_RaisesTrackEndedOnce_AfterSettle()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        DrainSettle(backend);            // leave the churn window
        backend.Update(MediaPlayerMusicBackend.MinPlayedSecondsForNaturalEnd);
        host.SimulateNaturalEnd();       // platform reports stopped + event

        Assert.Equal(1, ended);
        Assert.False(backend.IsTrackPlaying);

        backend.Update(0.016f);          // polling path must not double-report
        Assert.Equal(1, ended);
    }

    [Fact]
    public void Stop_NeverReportsAnEnd()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        DrainSettle(backend);
        backend.Stop();

        Assert.Equal(1, host.StopCount);
        Assert.False(backend.IsTrackPlaying);
        Assert.Equal(0, ended);
    }

    [Fact]
    public void StaleStopFromPriorTrack_WithinSettleWindow_DoesNotReportEnd()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        DrainSettle(backend);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        // A context switch in the core: Stop() immediately followed by Play(next).
        backend.Stop();
        backend.PlayTrack("battle", 0.0f, 0f);

        // The browser now delivers the OLD track's "stopped" signal, late, still inside the window.
        host.SimulateNaturalEnd();

        Assert.Equal(0, ended);
    }

    [Fact]
    public void StaleEventWhileStillPlaying_IsIgnored()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        DrainSettle(backend);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        // A spurious state-change while the player is genuinely playing must be ignored.
        host.RaiseStateChanged();

        Assert.Equal(0, ended);
        Assert.True(backend.IsTrackPlaying);
    }

    [Fact]
    public void Update_PollsForEnd_WhenPlatformEventNeverFires()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        var ended = 0;
        backend.TrackEnded += (_, _) => ended++;

        // The platform plays past the floor, then stops silently (no StateChanged);
        // a later poll notices the end.
        backend.Update(MediaPlayerMusicBackend.MinPlayedSecondsForNaturalEnd);
        host.StopWithoutEvent();
        backend.Update(0.016f); // the poll that notices the silent stop

        Assert.Equal(1, ended);
    }

    [Fact]
    public void The_platform_player_can_seek()
    {
        var (backend, _) = Create();

        Assert.True(backend.SupportsSeek);
    }

    [Fact]
    public void Position_reads_the_platform_player_while_a_track_is_audible()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        host.Position = TimeSpan.FromSeconds(13);
        Assert.Equal(TimeSpan.FromSeconds(13), backend.Position);

        backend.Stop();
        Assert.Equal(TimeSpan.Zero, backend.Position);
    }

    [Fact]
    public void Position_reads_the_platform_player_while_paused()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        host.Position = TimeSpan.FromSeconds(9);

        backend.Pause();

        Assert.Equal(TimeSpan.FromSeconds(9), backend.Position);
    }

    [Fact]
    public void Duration_reads_the_platform_player()
    {
        var (backend, host) = Create();
        host.Duration = TimeSpan.FromSeconds(95.5);

        Assert.Equal(TimeSpan.FromSeconds(95.5), backend.Duration);
    }


    [Fact]
    public void Seek_reapplies_when_the_src_load_resets_the_position()
    {
        // A fastSeek that lands before the element finished loading its new src is reset by the
        // load itself (currentTime snaps back to 0). The backend verifies on the following frames
        // and re-applies until the position sticks - the resume then audibly continues.
        var host = new FakeMediaPlayerHost { ResetPositionOnNextSeek = true };
        var (backend, _) = Create(host);
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));

        backend.Update(0.016f); // the src load's reset snaps to zero mid-frame; the verify re-applies

        Assert.Equal(1, host.LoadResetCount);
        Assert.Equal(2, host.SeekCount); // applied once + re-applied once: it stuck
        Assert.Equal(TimeSpan.FromSeconds(11.17), backend.Position);

        backend.Update(0.016f);
        backend.Update(0.016f);

        Assert.Equal(TimeSpan.FromSeconds(11.17), backend.Position); // sticks, never reapplied
    }

    [Fact]
    public void Seek_that_sticks_is_verified_once_and_not_reapplied()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));

        var seeksAfterApply = host.SeekCount;
        backend.Update(0.016f);
        backend.Update(0.016f);
        backend.Update(0.016f);

        Assert.Equal(TimeSpan.FromSeconds(11.17), backend.Position);
        Assert.Equal(seeksAfterApply, host.SeekCount);
    }

    [Fact]
    public void Seek_refused_while_the_element_loads_is_retried_until_it_sticks()
    {
        // The deferred resume seek fires at the swap, right after the new src load started: the
        // element refuses fastSeek while it is still loading (TrySeek false). The backend must
        // arm the verify anyway and retry on the following frames - giving up on the first
        // refusal is how the resume was lost on the web head (the track restarted from 0).
        var host = new FakeMediaPlayerHost { FailFirstSeekCount = 2 };
        var (backend, _) = Create(host);
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(14.77));  // refused: the element is still loading
        backend.Update(0.016f);                     // refused again
        backend.Update(0.016f);                     // accepted - the load finished

        Assert.Equal(3, host.SeekCount);
        Assert.Equal(TimeSpan.FromSeconds(14.77), backend.Position);
    }

    [Fact]
    public void A_refused_reseek_does_not_end_the_verify()
    {
        // Mid-verify refusals (the element not ready yet) must not drop the pending seek; only
        // the frame bound ends the verify.
        var host = new FakeMediaPlayerHost { FailFirstSeekCount = 2, ResetPositionOnNextSeek = true };
        var (backend, _) = Create(host);
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));  // refused (call 1): the loop arms anyway
        backend.Update(0.016f);                     // refused (call 2): the loop keeps going
        backend.Update(0.016f);                     // accepted, but the load resets (call 3)
        backend.Update(0.016f);                     // re-applied (call 4): it sticks

        Assert.Equal(4, host.SeekCount);
        Assert.Equal(TimeSpan.FromSeconds(11.17), backend.Position);
    }

    [Fact]
    public void Stop_cancels_a_pending_seek()
    {
        // A seek issued and then stopped: the verify must not spend its frame budget
        // re-applying a position to a stopped element and then report a confusing
        // "did not stick" line.
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));
        backend.Stop();
        backend.Update(0.016f);
        backend.Update(0.016f);
        backend.Update(0.016f);

        Assert.Equal(1, host.SeekCount); // applied once, never re-applied after the stop
    }

    [Fact]
    public void PlayTrack_cancels_the_stale_seek_of_the_previous_track()
    {
        // A seek issued on the old track, then the playlist advances: the stale target must
        // not be re-applied onto the NEW track (it would yank the new track to the old spot).
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));
        backend.PlayTrack("battle", 0.5f, 0f);
        backend.Update(0.016f);
        backend.Update(0.016f);
        backend.Update(0.016f);

        Assert.Equal(1, host.SeekCount); // applied once on the old track, never re-applied
        Assert.Equal("Content/Audio/battle.ogg", host.LastUri);
    }

    [Fact]
    public void Seek_that_never_sticks_is_reported_and_stops_reapplying()
    {
        // The platform keeps accepting the seek (no exception) but the position never moves
        // (e.g. a muted/not-yet-loaded element): the verify gives up at the bound and reports,
        // so a wedged element cannot spin the per-frame retry forever.
        var host = new FakeMediaPlayerHost { SeekResult = true, IgnoreSeekPosition = true };
        var (backend, _) = Create(host);
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(11.17));

        for (var frame = 0; frame < MediaPlayerMusicBackend.MaxSeekVerifyFrames + 1; frame++)
            backend.Update(0.016f);

        Assert.Equal(MediaPlayerMusicBackend.MaxSeekVerifyFrames + 1, host.SeekCount); // applied once + retried up to the bound, then stopped
    }

    [Fact]
    public void Seek_delegates_to_the_platform_player()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);

        backend.Seek(TimeSpan.FromSeconds(13));

        Assert.Equal(1, host.SeekCount);
        Assert.Equal(TimeSpan.FromSeconds(13), host.LastSeek);
    }

    [Fact]
    public void Seek_a_failed_platform_seek_is_reported_not_thrown()
    {
        var (backend, host) = Create();
        backend.PlayTrack("overworld", 0.5f, 0f);
        host.SeekResult = false;

        backend.Seek(TimeSpan.FromSeconds(13));

        Assert.Equal(1, host.SeekCount);
        Assert.Equal(TimeSpan.Zero, host.Position); // nothing moved
    }
}