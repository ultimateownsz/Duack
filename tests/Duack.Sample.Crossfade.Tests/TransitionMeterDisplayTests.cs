using Duack.Sample.Crossfade;
using Xunit;

namespace Duack.Sample.Crossfade.Tests;

public class TransitionMeterDisplayTests
{
    [Fact]
    public void FreshFadeIn_ShowsNoOutgoingBar()
    {
        var (outWidth, inWidth) = TransitionMeterDisplay.Widths(
            isTransitioning: true, hasActiveTrack: true, progress: 0.5f, hasOutgoingTrack: false);

        Assert.Equal(0f, outWidth);
        Assert.Equal(50f, inWidth);
    }

    [Fact]
    public void Crossfade_SplitsTheBarsAroundTheProgress()
    {
        var (outWidth, inWidth) = TransitionMeterDisplay.Widths(
            isTransitioning: true, hasActiveTrack: true, progress: 0.25f, hasOutgoingTrack: true);

        Assert.Equal(75f, outWidth);
        Assert.Equal(25f, inWidth);
    }

    [Fact]
    public void SteadyPlaying_ShowsAFullIncomingBar()
    {
        var (outWidth, inWidth) = TransitionMeterDisplay.Widths(
            isTransitioning: false, hasActiveTrack: true, progress: 1f, hasOutgoingTrack: false);

        Assert.Equal(0f, outWidth);
        Assert.Equal(100f, inWidth);
    }

    [Fact]
    public void Stopped_ShowsBothBarsEmpty()
    {
        var (outWidth, inWidth) = TransitionMeterDisplay.Widths(
            isTransitioning: false, hasActiveTrack: false, progress: 1f, hasOutgoingTrack: false);

        Assert.Equal(0f, outWidth);
        Assert.Equal(0f, inWidth);
    }

    [Fact]
    public void Progress_ClampsInsideTheUnitRange()
    {
        var (_, inWidth) = TransitionMeterDisplay.Widths(
            isTransitioning: true, hasActiveTrack: true, progress: 1.5f, hasOutgoingTrack: true);

        Assert.Equal(100f, inWidth);
    }

    [Fact]
    public void TransitionLength_ScalesWithTheMeasuredGap()
    {
        Assert.Equal(60, TransitionMeterDisplay.TransitionMilliseconds(16));
        Assert.Equal(200, TransitionMeterDisplay.TransitionMilliseconds(100));
        Assert.Equal(400, TransitionMeterDisplay.TransitionMilliseconds(500));
    }
}
