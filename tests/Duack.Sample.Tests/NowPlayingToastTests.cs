using Duack.Sample.Crossfade;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the now-playing toast's visibility: a track change is an event with no world
/// position, so its announcement lives in a corner toast - it appears when the active
/// track's identity changes, holds for the authored hold, fades out, and re-arms when
/// another change lands mid-fade. The heads draw it only while the model says visible;
/// the model is fed from the manager's current-track readback (null when nothing plays).
/// </summary>
public class NowPlayingToastTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void With_no_track_playing_the_toast_stays_hidden()
    {
        var toast = new NowPlayingToast();

        toast.Update(null, Dt);

        Assert.False(toast.Visible);
    }

    [Fact]
    public void A_track_change_shows_the_toast_with_the_new_track_name()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);

        toast.Update("hospital", Dt);

        Assert.True(toast.Visible);
        Assert.Equal("Now playing: hospital", toast.Text);
    }

    [Fact]
    public void The_toast_holds_visible_through_the_authored_hold()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("hospital", Dt);   // announces; the hold starts full

        Advance(toast, "hospital", NowPlayingToast.HoldSeconds - Dt);

        Assert.True(toast.Visible);
        Assert.Equal(1f, toast.Alpha);
    }

    [Fact]
    public void The_toast_fades_out_after_the_hold_and_hides()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("hospital", Dt);

        // Past the hold by one step: the fade has begun - still visible, no longer full.
        Advance(toast, "hospital", NowPlayingToast.HoldSeconds + Dt);
        Assert.True(toast.Visible);
        Assert.True(toast.Alpha is > 0f and < 1f, $"expected a just-started fade, was {toast.Alpha}");

        // Past the fade: gone - the toast is event feedback, not a persistent element.
        Advance(toast, "hospital", NowPlayingToast.FadeSeconds);
        Assert.False(toast.Visible);
        Assert.Equal(0f, toast.Alpha);
    }

    [Fact]
    public void A_change_mid_fade_re_arms_the_toast_with_the_new_name()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("battle", Dt);
        Advance(toast, "battle", NowPlayingToast.HoldSeconds + NowPlayingToast.FadeSeconds / 2f);
        Assert.True(toast.Alpha < 1f, "the toast must be mid-fade for this pin to mean anything");

        toast.Update("overworld", Dt);

        Assert.True(toast.Visible);
        Assert.Equal(1f, toast.Alpha);
        Assert.Equal("Now playing: overworld", toast.Text);
    }

    [Fact]
    public void The_same_track_readback_does_not_extend_the_hold()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("battle", Dt);

        // The readback repeats every frame while the track plays; the hold must still
        // run out on schedule - a steady readback is not a new event.
        Advance(toast, "battle", NowPlayingToast.HoldSeconds + Dt);

        Assert.True(toast.Alpha < 1f, $"the hold must expire on schedule, alpha was {toast.Alpha}");
    }

    [Fact]
    public void Stopping_does_not_cut_a_visible_toast_short()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("battle", Dt);
        Advance(toast, "battle", NowPlayingToast.HoldSeconds / 2f);

        // The readback drops to null (stop): the toast already on screen finishes its
        // course - it reports the change that happened, the status line owns the state.
        toast.Update(null, Dt);
        Assert.True(toast.Visible);

        Advance(toast, null, NowPlayingToast.HoldSeconds / 2f + Dt + NowPlayingToast.FadeSeconds);
        Assert.False(toast.Visible);
        Assert.Equal(0f, toast.Alpha);
    }

    [Fact]
    public void The_same_track_after_a_stop_announces_again()
    {
        var toast = new NowPlayingToast();
        toast.Update(null, Dt);
        toast.Update("battle", Dt);
        Advance(toast, "battle", NowPlayingToast.HoldSeconds + NowPlayingToast.FadeSeconds + Dt);
        Assert.False(toast.Visible);

        toast.Update(null, Dt);       // stopped
        toast.Update("battle", Dt);   // the same track starts again

        Assert.True(toast.Visible);
        Assert.Equal("Now playing: battle", toast.Text);
    }

    /// <summary>Advances the toast in fixed steps; the announcing call itself consumes no
    /// time, so every duration here is measured from the announce.</summary>
    private static void Advance(NowPlayingToast toast, string? readback, float seconds, float step = Dt)
    {
        for (var elapsed = 0f; elapsed < seconds; elapsed += step)
            toast.Update(readback, step);
    }
}
