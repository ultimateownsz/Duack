using Duack.Sample.Core;
using Xunit;

public class TransitionMeterDisplayTests
{
    [Fact]
    public void FreshFadeIn_FillsWithProgress()
    {
        Assert.Equal(50f, TransitionMeterDisplay.FillPercent(true, true, 0.5f));
        Assert.Equal(2f, TransitionMeterDisplay.FillPercent(true, true, 0.02f));
        Assert.Equal(98f, TransitionMeterDisplay.FillPercent(true, true, 0.98f));
    }

    [Fact]
    public void Progress_ClampsInsideTheUnitRange()
    {
        Assert.Equal(100f, TransitionMeterDisplay.FillPercent(true, true, 1.5f));
        Assert.Equal(0f, TransitionMeterDisplay.FillPercent(true, true, -0.5f));
    }

    [Fact]
    public void SteadyPlaying_ShowsAFullBar()
    {
        Assert.Equal(100f, TransitionMeterDisplay.FillPercent(false, true, 1f));
    }

    [Fact]
    public void Stopped_ShowsAnEmptyBar()
    {
        Assert.Equal(0f, TransitionMeterDisplay.FillPercent(false, false, 1f));
    }
}
