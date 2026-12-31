using Duack.Sample.Dungeon;
using Xunit;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the voice-slot row's visibility (#353): the bars are the display's on-demand part,
/// shown only while the limiter is under pressure — the active count reaching the authored
/// threshold shows the row, dropping back under it starts the authored hold, and the row
/// hides when the hold expires. The heads drive this model from the frame's
/// <c>SfxManager.ActiveVoiceCount</c> and draw the row only while it says visible.
/// </summary>
public class VoicesDisplayVisibilityTests
{
    [Fact]
    public void Below_the_threshold_the_row_stays_hidden()
    {
        var display = new VoicesDisplayVisibility();

        display.Update(DungeonTuning.VoicesShowThreshold - 1, DungeonTestPlay.Dt);

        Assert.False(display.Visible);
    }

    [Fact]
    public void Reaching_the_threshold_shows_the_row()
    {
        var display = new VoicesDisplayVisibility();
        display.Update(DungeonTuning.VoicesShowThreshold - 1, DungeonTestPlay.Dt);

        display.Update(DungeonTuning.VoicesShowThreshold, DungeonTestPlay.Dt);

        Assert.True(display.Visible);
    }

    [Fact]
    public void The_row_lingers_through_a_dip_back_under_the_threshold()
    {
        var display = new VoicesDisplayVisibility();
        display.Update(DungeonTuning.VoicesShowThreshold, DungeonTestPlay.Dt);

        // The count dips back under: the row holds for the authored hold instead of
        // vanishing at once — a burst's spike and the drain behind it stay visible.
        display.Update(DungeonTuning.VoicesShowThreshold - 1, DungeonTuning.VoicesHoldSeconds / 2f);

        Assert.True(display.Visible);
    }

    [Fact]
    public void The_row_hides_after_the_hold_expires()
    {
        var display = new VoicesDisplayVisibility();
        display.Update(DungeonTuning.VoicesShowThreshold, DungeonTestPlay.Dt);
        display.Update(DungeonTuning.VoicesShowThreshold - 1, DungeonTuning.VoicesHoldSeconds / 2f);

        display.Update(DungeonTuning.VoicesShowThreshold - 1, DungeonTuning.VoicesHoldSeconds);

        Assert.False(display.Visible);
    }
}
