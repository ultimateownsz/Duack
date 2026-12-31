using System;
using Duack.Sample.Dungeon;
using Xunit;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the mix-state icon's color math (#351): the settled endpoints land exactly on the
/// authored tints, the mid-fade color rides the transition's progress, and an interrupted
/// fade continues from the color on screen instead of snapping.
/// </summary>
public class MixStateIconTests
{
    private static MixStateIcon NewIcon() => new();

    [Fact]
    public void Settled_combat_holds_the_warm_tint()
    {
        var icon = NewIcon();
        icon.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);

        var expected = IconLook.FromRgb(DungeonTuning.VignetteWarmTintRgb);
        Assert.Equal(expected, icon.Displayed);
    }

    [Fact]
    public void Settled_calm_holds_the_cool_tint()
    {
        var icon = NewIcon();
        icon.Update(isTransitioning: false, currentStateName: DungeonMix.Calm.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);

        var expected = IconLook.FromRgb(DungeonTuning.VignetteCoolTintRgb);
        Assert.Equal(expected, icon.Displayed);
    }

    [Fact]
    public void The_mid_fade_color_interpolates_at_the_transition_progress()
    {
        var icon = NewIcon();
        // Settle into combat, then ease toward calm: halfway through the ease the color
        // reads the midpoint of the two settled tints.
        icon.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);
        icon.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Calm.Name(),
            elapsedSeconds: DungeonTuning.MixCalmFadeSeconds / 2f, durationSeconds: DungeonTuning.MixCalmFadeSeconds);

        var look = icon.Displayed;
        var calm = IconLook.FromRgb(DungeonTuning.VignetteCoolTintRgb);
        var combat = IconLook.FromRgb(DungeonTuning.VignetteWarmTintRgb);
        Assert.True(MathF.Abs(look.R - (calm.R + combat.R) / 2f) < 0.001f,
            $"mid-fade tint R must read the progress midpoint: {look.R}");
        Assert.True(MathF.Abs(look.G - (calm.G + combat.G) / 2f) < 0.001f,
            $"mid-fade tint G must blend: {look.G}");
        Assert.True(MathF.Abs(look.B - (calm.B + combat.B) / 2f) < 0.001f,
            $"mid-fade tint B must blend: {look.B}");
    }

    [Fact]
    public void An_interrupted_fade_continues_from_the_displayed_color()
    {
        var icon = NewIcon();
        // Settle into combat, ease toward calm, then the pack presses again mid-fade:
        // the retarget to combat must continue from the color on screen.
        icon.Update(isTransitioning: false, currentStateName: DungeonMix.Combat.Name(), toStateName: null,
            elapsedSeconds: 0f, durationSeconds: 0f);
        icon.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Calm.Name(),
            elapsedSeconds: 1.5f, durationSeconds: DungeonTuning.MixCalmFadeSeconds);
        var midFade = icon.Displayed.R;

        icon.Update(isTransitioning: true, currentStateName: null, toStateName: DungeonMix.Combat.Name(),
            elapsedSeconds: 0f, durationSeconds: DungeonTuning.MixCombatFadeSeconds);

        Assert.True(MathF.Abs(icon.Displayed.R - midFade) < 0.05f,
            $"the interrupted fade must continue from the displayed color: {midFade} -> {icon.Displayed.R}");
    }
}
