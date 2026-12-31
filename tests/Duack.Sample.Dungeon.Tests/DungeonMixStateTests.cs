using System;
using System.Collections.Generic;
using Duack.Sample.Dungeon;
using Xunit;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the gameplay-driven mix-state driver: combat while the pack presses (the authored
/// count inside the pressure radius, or one chaser point-blank), calm once it thins, the
/// hysteresis band between the thresholds, and the both-direction startup sync check
/// between the <see cref="DungeonMix"/> enum and the authored table.
/// </summary>
public class DungeonMixStateTests
{
    private static DungeonEnemy At(float x, float y) => new(x, y, 1);

    private static List<DungeonEnemy> Pack(int count, float x = 0f, float y = 0f)
    {
        var pack = new List<DungeonEnemy>();
        for (var i = 0; i < count; i++)
            pack.Add(At(x, y));
        return pack;
    }

    private static MixStateSetup NewDriver() =>
        new(DungeonAudio.BuildConfig());

    [Fact]
    public void The_run_boots_calm_on_a_quiet_field()
    {
        var driver = NewDriver();

        driver.Update(1f / 60f, playerX: 0f, playerY: 0f, enemies: Pack(0));

        Assert.Equal(DungeonMix.Calm.Name(), driver.CurrentState);
        Assert.False(driver.IsTransitioning);
    }

    [Fact]
    public void Combat_engages_while_the_pack_presses_and_settles_back_when_it_thins()
    {
        var driver = NewDriver();
        var config = DungeonAudio.BuildConfig();

        // A pack at or past the enter count drives combat; the eased transition names it.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount));
        Assert.True(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Combat.Name(), driver.ToState);

        // Steps past the fade's duration settle into combat and the telemetry clears.
        for (var i = 0; i < 90; i++)
            driver.Update(DungeonTuning.MixCombatFadeSeconds / 30f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount));
        Assert.False(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);

        // Thinning past the release threshold begins the calm transition: the two
        // survivors stand inside the pressure radius but out of point-blank range,
        // so "thinned" means the count dropped, not that point-blank pressure left.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCalmReleaseCount, x: 150f));
        Assert.True(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Calm.Name(), driver.ToState);
    }

    [Fact]
    public void The_driver_holds_its_state_between_the_thresholds()
    {
        var driver = NewDriver();
        var between = DungeonTuning.MixCalmReleaseCount + 1;
        Assert.True(between > DungeonTuning.MixCalmReleaseCount && between < DungeonTuning.MixCombatEnterCount,
            "the test needs a count strictly between the release and enter thresholds");

        // Settle into combat first, then hold a pack too thin to re-enter but too thick
        // to release: the state must not flap in either direction.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount + 10));
        for (var i = 0; i < 90; i++)
            driver.Update(1f / 60f, 0f, 0f, Pack(between));
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);

        driver.Update(1f / 60f, 0f, 0f, Pack(between));
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);
    }

    [Fact]
    public void A_point_blank_chaser_holds_combat_on_its_own()
    {
        var driver = NewDriver();
        var lone = new List<DungeonEnemy> { At(DungeonTuning.MixPointBlankRadius, 0f) };

        driver.Update(1f / 60f, 0f, 0f, lone);
        Assert.True(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Combat.Name(), driver.ToState);

        for (var i = 0; i < 90; i++)
            driver.Update(1f / 60f, 0f, 0f, lone);
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);
    }

    [Fact]
    public void The_last_point_blank_enemy_holds_combat_then_its_death_releases_calm()
    {
        var driver = NewDriver();

        // Combat settles at the enter count, then the pack thins to one chaser
        // standing point-blank: the survivor holds combat on its own - no new
        // transition, the mix stays where the fight left it.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount));
        for (var i = 0; i < 90; i++)
            driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount));
        Assert.False(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);

        var last = new List<DungeonEnemy> { At(DungeonTuning.MixPointBlankRadius, 0f) };
        for (var i = 0; i < 90; i++)
            driver.Update(1f / 60f, 0f, 0f, last);
        Assert.False(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Combat.Name(), driver.CurrentState);

        // The survivor goes down: the pack has thinned past the release count and
        // nothing is point-blank, so the calm fade begins.
        driver.Update(1f / 60f, 0f, 0f, Array.Empty<DungeonEnemy>());
        Assert.True(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Calm.Name(), driver.ToState);
    }

    [Fact]
    public void Describe_reads_the_state_and_the_live_pressure_counts()
    {
        var music = new BusMixer();
        var driver = new MixStateSetup(DungeonAudio.BuildConfig(), music);

        // The quiet field: calm, settled, nobody in radius.
        driver.Update(1f / 60f, 0f, 0f, Array.Empty<DungeonEnemy>());
        Assert.Contains("state=calm", driver.Describe());
        Assert.Contains("press=0", driver.Describe());

        // The pack presses: the readback names combat mid-flight (the core's readback
        // is null while an ease is in flight, so ToState names the target) and the
        // live pressure count rides the same line.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount));
        Assert.Contains("state=none", driver.Describe());
        Assert.Contains("to=combat", driver.Describe());
        Assert.Contains($"press={DungeonTuning.MixCombatEnterCount}", driver.Describe());
    }

    [Fact]
    public void An_unknown_state_name_throws_at_startup()
    {
        var config = DungeonAudio.BuildConfig();
        config.MixStates["boss"] = new MixStateConfig();

        Assert.Throws<InvalidOperationException>(() => new MixStateSetup(config));
    }

    [Fact]
    public void A_missing_state_throws_at_startup()
    {
        var config = DungeonAudio.BuildConfig();
        config.MixStates.Remove(DungeonMix.Calm.Name());

        Assert.Throws<InvalidOperationException>(() => new MixStateSetup(config));
    }

    [Fact]
    public void The_calm_fade_interrupts_from_the_mid_fade_factors_toward_combat()
    {
        var music = new BusMixer();
        var config = DungeonAudio.BuildConfig();
        var driver = new MixStateSetup(config, music);

        // Combat settles, then the field thins: the calm fade begins.
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount + 10));
        for (var i = 0; i < 90; i++)
            driver.Update(1f / 60f, 0f, 0f, Array.Empty<DungeonEnemy>());
        Assert.True(driver.IsTransitioning);
        Assert.Equal(DungeonMix.Calm.Name(), driver.ToState);

        // Part-way into the calm fade the pack presses again: the driver retargets to
        // combat from the mid-fade factors, never restarting from zero.
        var midFadeFactor = music.StateFactorOf(BusNames.Music);
        Assert.True(midFadeFactor is > 0f and < 1f, "the calm fade must be mid-flight");
        driver.Update(1f / 60f, 0f, 0f, Pack(DungeonTuning.MixCombatEnterCount + 10));

        Assert.Equal(DungeonMix.Combat.Name(), driver.ToState);
        var afterInterrupt = music.StateFactorOf(BusNames.Music);
        Assert.True(MathF.Abs(afterInterrupt - midFadeFactor) < 0.05f,
            $"the interrupted fade must continue from the mid-fade factors, not snap: {midFadeFactor} -> {afterInterrupt}");
    }
}
