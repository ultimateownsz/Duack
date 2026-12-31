namespace Duack.Sample.Dungeon;

/// <summary>
/// The voice-slot row's visibility (#353): the bars are the display's on-demand part —
/// they show only while the limiter is under pressure, so an idle screen does not spend
/// its attention on eight dormant slots. The active count reaching the authored threshold
/// shows the row; dropping back under it starts the authored hold, and the row hides when
/// the hold expires — a burst's spike and the drain behind it both stay visible.
/// </summary>
public sealed class VoicesDisplayVisibility
{
    private float _holdRemaining;

    /// <summary>Whether the heads draw the slot row this frame.</summary>
    public bool Visible { get; private set; }

    /// <summary>
    /// Advances the row from the frame's active-voice count: at or above the threshold the
    /// row shows and the hold is full again; below it, the hold runs down and the row
    /// hides when it expires.
    /// </summary>
    public void Update(int activeCount, float deltaSeconds)
    {
        if (activeCount >= DungeonTuning.VoicesShowThreshold)
        {
            Visible = true;
            _holdRemaining = DungeonTuning.VoicesHoldSeconds;
            return;
        }
        if (!Visible)
            return;
        _holdRemaining -= deltaSeconds;
        if (_holdRemaining <= 0f)
            Visible = false;
    }
}
