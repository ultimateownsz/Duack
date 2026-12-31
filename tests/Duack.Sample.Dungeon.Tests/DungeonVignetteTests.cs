using System;
using Duack.Sample.Dungeon;
using Xunit;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the mix-state vignette's look math (#343): the settled endpoints land exactly on
/// the authored looks, the mid-fade interpolation rides the transition's progress, and an
/// interrupted fade continues from the alpha on screen instead of snapping.
/// </summary>
public class DungeonVignetteTests
{
    private static MixVignette NewVignette() => new();

    [Fact]
    public void Settled_combat_holds_the_warm_tint_at_its_authored_max_alpha()
    {
        var vignette = NewVignette();
        vignette.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);

        var expected = VignetteLook.FromRgb(DungeonTuning.VignetteWarmTintRgb, DungeonTuning.VignetteCombatAlpha);
        Assert.Equal(expected, vignette.Displayed);
    }

    [Fact]
    public void Settled_calm_holds_the_cool_tint_at_its_authored_near_zero_alpha()
    {
        var vignette = NewVignette();
        vignette.Update(isTransitioning: false, currentStateName: DungeonMix.Calm.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);

        var expected = VignetteLook.FromRgb(DungeonTuning.VignetteCoolTintRgb, DungeonTuning.VignetteCalmAlpha);
        Assert.Equal(expected, vignette.Displayed);
    }

    [Fact]
    public void The_mid_fade_look_interpolates_at_the_transition_progress()
    {
        var vignette = NewVignette();
        // Settle into combat, then ease toward calm: halfway through the ease the look
        // reads the midpoint of the two settled endpoints.
        vignette.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);
        vignette.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Calm.Name(),
            elapsedSeconds: DungeonTuning.MixCalmFadeSeconds / 2f, durationSeconds: DungeonTuning.MixCalmFadeSeconds);

        var look = vignette.Displayed;
        var calm = VignetteLook.FromRgb(DungeonTuning.VignetteCoolTintRgb, DungeonTuning.VignetteCalmAlpha);
        var combat = VignetteLook.FromRgb(DungeonTuning.VignetteWarmTintRgb, DungeonTuning.VignetteCombatAlpha);
        Assert.True(MathF.Abs(look.A - (calm.A + combat.A) / 2f) < 0.001f,
            $"mid-fade alpha must read the progress midpoint: {look.A}");
        Assert.True(MathF.Abs(look.R - (calm.R + combat.R) / 2f) < 0.001f,
            $"mid-fade tint R must blend: {look.R}");
        Assert.True(MathF.Abs(look.B - (calm.B + combat.B) / 2f) < 0.001f,
            $"mid-fade tint B must blend: {look.B}");
    }

    [Fact]
    public void An_interrupted_fade_continues_from_the_displayed_alpha()
    {
        var vignette = NewVignette();
        // Settle into combat, ease toward calm, then the pack presses again mid-fade:
        // the retarget to combat must continue from the alpha on screen.
        vignette.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);
        vignette.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Calm.Name(),
            elapsedSeconds: 1.5f, durationSeconds: DungeonTuning.MixCalmFadeSeconds);
        var midFade = vignette.Displayed.A;

        vignette.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Combat.Name(),
            elapsedSeconds: 0f, durationSeconds: DungeonTuning.MixCombatFadeSeconds);

        Assert.True(MathF.Abs(vignette.Displayed.A - midFade) < 0.05f,
            $"the interrupted fade must continue from the displayed alpha: {midFade} -> {vignette.Displayed.A}");
    }
}
