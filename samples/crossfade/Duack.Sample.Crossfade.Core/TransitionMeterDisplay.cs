using System;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The transition meter's bar widths, engine-free so the headless sample tests
/// pin the rule and the web head's Razor component stays a thin renderer. A
/// fresh fade-in (no outgoing track - the manager starts from silence) must not
/// fabricate a declining outgoing bar: only a real crossfade between two tracks
/// moves both bars.
/// </summary>
public static class TransitionMeterDisplay
{
    /// <returns>The outgoing and incoming bar widths in percent.</returns>
    public static (float Out, float In) Widths(bool isTransitioning, bool hasActiveTrack, float progress, bool hasOutgoingTrack)
    {
        if (isTransitioning)
        {
            var clamped = Math.Clamp(progress, 0f, 1f);
            return (hasOutgoingTrack ? (1f - clamped) * 100f : 0f, clamped * 100f);
        }
        return (0f, hasActiveTrack ? 100f : 0f);
    }

    /// <summary>The bars' CSS transition length: twice the measured gap between
    /// refreshes, clamped to 60-400ms. A browser that delivers updates sparsely
    /// (Edge's slower game tick) gets a glide long enough to bridge the gaps, a
    /// fast one (Firefox at 60fps) stays snappy - one adaptive rule, no browser
    /// sniffing, so the motion reads the same on every browser.</summary>
    public static int TransitionMilliseconds(double gapMilliseconds) =>
        Math.Clamp((int)Math.Round(gapMilliseconds * 2), 60, 400);
}
