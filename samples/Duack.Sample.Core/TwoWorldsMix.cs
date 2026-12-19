namespace Duack.Sample.Core;

/// <summary>
/// The two-worlds prototype's effective-fade model, composed game-side from the
/// live mix-state readback only (experiment 10's no-new-API premise): the
/// crossfade's progress toward world B, pulled back toward world A by the duck
/// meter while an SFX cue ducks the music. Tile solidity gates on it, and the
/// beatmatch riddle's gate opens when the effective fade holds the equal-power
/// midpoint - the point where both world tracks sound equally loud.
/// </summary>
public sealed class TwoWorldsMix
{
    /// <summary>Effective fade at which world-B tiles solidify (the criterion's "solid above 70% toward world B").</summary>
    public const double SolidTowardB = 0.7;

    /// <summary>Effective fade below which world-A tiles solidify again.</summary>
    public const double SolidTowardA = 0.3;

    /// <summary>How far off the equal-power midpoint the hold still counts.</summary>
    public const double MidpointTolerance = 0.05;

    /// <summary>How long the effective fade must sit on the midpoint for the riddle gate (beat-grid refinement lands with the audio wiring).</summary>
    public const double HoldSeconds = 2.0;

    /// <summary>The crossfade progress with the duck pull applied; 0 = fully world A, 1 = fully world B.</summary>
    public double EffectiveProgress { get; private set; }

    /// <summary>Seconds accumulated on the midpoint hold; any frame outside the band resets it.</summary>
    public double MidpointHoldSeconds { get; private set; }

    /// <summary>Whether the effective fade sits inside the midpoint band right now.</summary>
    public bool OnTheMidpointHold => Math.Abs(EffectiveProgress - 0.5) <= MidpointTolerance;

    /// <summary>The riddle gate, open once the hold completes; solved stays solved.</summary>
    public bool RiddleGateOpen { get; private set; }

    public void Update(bool isTransitioning, double transitionProgress, double duckRatio, double dtSeconds)
    {
        var progress = Math.Clamp(transitionProgress, 0.0, 1.0);
        var duck = Math.Clamp(duckRatio, 0.0, 1.0);
        EffectiveProgress = Math.Clamp(progress * (1.0 - duck), 0.0, 1.0);

        MidpointHoldSeconds = OnTheMidpointHold ? MidpointHoldSeconds + Math.Max(dtSeconds, 0) : 0.0;
        if (MidpointHoldSeconds >= HoldSeconds)
            RiddleGateOpen = true;
    }
}
