namespace Duack.Sample.Core;

/// <summary>
/// The transition meter's fill rule: one bar, filling with the incoming
/// track's progress (0 when stopped, full while a track plays steady).
/// </summary>
public static class TransitionMeterDisplay
{
    public static float FillPercent(bool isTransitioning, bool hasActiveTrack, float progress)
    {
        if (!isTransitioning)
            return hasActiveTrack ? 100f : 0f;
        return Math.Clamp(progress, 0f, 1f) * 100f;
    }
}
