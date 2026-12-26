using System;
using System.Collections.Generic;
using System.Linq;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the survivors loop (#293): points from kills, a level-up pause with a choice of
/// simple upgrades, the spend model advancing the next threshold, effective stats moving
/// with upgrade levels, runs ending on going down, and the next run carrying the chosen
/// upgrades while resetting everything else. The audio-preview upgrade screen (#171's
/// thread) is a later-phase idea and is deliberately not here.
/// </summary>
public class DungeonUpgradeTests
{
    private static DungeonController NewGame() => new(new Random(1234));

    [Fact]
    public void A_kill_awards_the_authored_points()
    {
        var game = NewGame();

        // A bullet kill from a fresh run: no purchases yet, so score is purely the kill.
        var kills = DungeonTestPlay.ShootKillNearest(game);

        Assert.True(kills >= 1);
        Assert.Equal(DungeonTuning.PointsPerKill * game.Kills, game.Score);
    }

    [Fact]
    public void Crossing_the_threshold_pauses_the_world_with_three_choices()
    {
        var game = NewGame();
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);

        Assert.Equal(DungeonPhase.UpgradeChoice, game.Phase);
        Assert.Equal(DungeonTuning.ChoicesOffered, game.PendingChoices.Count);
        Assert.True(game.PendingChoices.Select(c => c.Name).Distinct().Count() == game.PendingChoices.Count,
            "the choices must be distinct upgrades");

        // The pause is real: held input moves nothing while the menu is up.
        var held = new DungeonInput(1f, 1f, Dash: true);
        var (px, py) = (game.PlayerX, game.PlayerY);
        game.Update(DungeonTestPlay.Dt, held);
        game.Update(DungeonTestPlay.Dt, held);
        Assert.Equal(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
    }

    [Fact]
    public void Choosing_an_upgrade_resumes_play_and_applies_it()
    {
        var game = NewGame();
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);
        var choice = game.PendingChoices[0];

        game.ChooseUpgrade(0);

        Assert.Equal(DungeonPhase.Running, game.Phase);
        Assert.Equal(1, game.UpgradeLevels[choice.Name]);
        switch (choice.Name)
        {
            case DungeonUpgrades.SwiftBoots:
                Assert.Equal(DungeonTuning.WalkSpeed * (1f + DungeonTuning.WalkSpeedGainPerLevel), game.EffectiveWalkSpeed, 2f);
                break;
            case DungeonUpgrades.RapidFire:
                Assert.Equal(DungeonTuning.FireIntervalSeconds * (1f - DungeonTuning.RapidFireReductionPerLevel), game.EffectiveFireInterval, 3f);
                break;
            case DungeonUpgrades.TwinShot:
                Assert.Equal(2, game.EffectiveBulletCount);
                break;
            case DungeonUpgrades.HeavyRounds:
                Assert.Equal(DungeonTuning.BulletDamage + 1, game.EffectiveBulletDamage);
                break;
            case DungeonUpgrades.Dash:
                Assert.True(game.DashUnlocked);
                break;
            case DungeonUpgrades.DeepLungs:
                Assert.Equal(DungeonTuning.DashCooldownSeconds * (1f - DungeonTuning.DeepLungsReductionPerLevel), game.EffectiveDashCooldown, 3f);
                break;
            case DungeonUpgrades.IronSkin:
                Assert.Equal(DungeonTuning.PlayerMaxHealth + DungeonTuning.IronSkinHealthPerLevel, game.EffectiveMaxHealth);
                break;
        }
    }

    [Fact]
    public void The_purchase_spends_the_points_and_advances_the_threshold()
    {
        var game = NewGame();
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);
        var scoreAtMenu = game.Score;

        game.ChooseUpgrade(0);

        Assert.Equal(scoreAtMenu - DungeonTuning.FirstUpgradeThreshold, game.Score);
        Assert.Equal(DungeonTuning.FirstUpgradeThreshold + DungeonTuning.UpgradeThresholdStep, game.NextUpgradeThreshold);
    }

    [Fact]
    public void Invalid_choice_slots_are_ignored()
    {
        var game = NewGame();
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);
        var choices = game.PendingChoices.ToList();

        game.ChooseUpgrade(-1);
        game.ChooseUpgrade(99);
        Assert.Equal(DungeonPhase.UpgradeChoice, game.Phase);
        Assert.Equal(choices, game.PendingChoices.ToList());

        // Choosing outside the menu is a no-op too.
        game.ChooseUpgrade(0); // a real pick, back to Running
        game.ChooseUpgrade(0);
        Assert.Equal(DungeonPhase.Running, game.Phase);
        Assert.Equal(1, game.UpgradeLevels[choices[0].Name]);
    }

    [Fact]
    public void Draw_choices_excludes_maxed_upgrades_and_fills_from_the_rest()
    {
        var all = new Dictionary<string, int>
        {
            [DungeonUpgrades.SwiftBoots] = DungeonTuning.WalkSpeedMaxLevel,
            [DungeonUpgrades.RapidFire] = DungeonTuning.RapidFireMaxLevel,
            [DungeonUpgrades.TwinShot] = 0,
            [DungeonUpgrades.HeavyRounds] = 0,
            [DungeonUpgrades.Dash] = DungeonTuning.DashMaxLevel,
            [DungeonUpgrades.DeepLungs] = 1,
            [DungeonUpgrades.IronSkin] = DungeonTuning.IronSkinMaxLevel,
        };

        var choices = DungeonUpgrades.DrawChoices(all, new Random(5));

        // Exactly three upgrades remain eligible, so the menu offers all three — never a
        // maxed one, and the dash-dependent one rides along once dash is owned.
        Assert.Equal(3, choices.Count);
        Assert.DoesNotContain(DungeonUpgrades.SwiftBoots, choices);
        Assert.DoesNotContain(DungeonUpgrades.RapidFire, choices);
        Assert.DoesNotContain(DungeonUpgrades.Dash, choices);
        Assert.DoesNotContain(DungeonUpgrades.IronSkin, choices);
        Assert.Contains(DungeonUpgrades.TwinShot, choices);
        Assert.Contains(DungeonUpgrades.HeavyRounds, choices);
        Assert.Contains(DungeonUpgrades.DeepLungs, choices);
    }

    [Fact]
    public void Draw_choices_hides_upgrades_whose_prerequisite_is_not_owned()
    {
        // Deep Lungs sharpens the dash — meaningless before dash is owned (#296). With
        // everything else maxed and dash unbought, dash itself is the only eligible draw
        // and Deep Lungs stays hidden.
        var all = new Dictionary<string, int>
        {
            [DungeonUpgrades.SwiftBoots] = DungeonTuning.WalkSpeedMaxLevel,
            [DungeonUpgrades.RapidFire] = DungeonTuning.RapidFireMaxLevel,
            [DungeonUpgrades.TwinShot] = DungeonTuning.TwinShotMaxLevel,
            [DungeonUpgrades.HeavyRounds] = DungeonTuning.HeavyRoundsMaxLevel,
            [DungeonUpgrades.Dash] = 0,
            [DungeonUpgrades.DeepLungs] = 0,
            [DungeonUpgrades.IronSkin] = DungeonTuning.IronSkinMaxLevel,
        };

        var choices = DungeonUpgrades.DrawChoices(all, new Random(5));
        Assert.Single(choices);
        Assert.Equal(DungeonUpgrades.Dash, choices[0]);

        // With dash owned, the pool opens up: Deep Lungs becomes the only eligible draw.
        all[DungeonUpgrades.Dash] = 1;
        choices = DungeonUpgrades.DrawChoices(all, new Random(5));
        Assert.Single(choices);
        Assert.Equal(DungeonUpgrades.DeepLungs, choices[0]);
    }

    [Fact]
    public void Draw_choices_offers_everything_when_the_pool_is_short()
    {
        var all = new Dictionary<string, int>
        {
            [DungeonUpgrades.SwiftBoots] = DungeonTuning.WalkSpeedMaxLevel,
            [DungeonUpgrades.RapidFire] = DungeonTuning.RapidFireMaxLevel,
            [DungeonUpgrades.TwinShot] = DungeonTuning.TwinShotMaxLevel,
            [DungeonUpgrades.HeavyRounds] = DungeonTuning.HeavyRoundsMaxLevel,
            [DungeonUpgrades.Dash] = DungeonTuning.DashMaxLevel,
            [DungeonUpgrades.DeepLungs] = DungeonTuning.DeepLungsMaxLevel,
            [DungeonUpgrades.IronSkin] = 1,
        };

        var choices = DungeonUpgrades.DrawChoices(all, new Random(5));

        Assert.Single(choices);
        Assert.Equal(DungeonUpgrades.IronSkin, choices[0]);
    }

    [Fact]
    public void Draw_choices_is_empty_when_every_upgrade_is_maxed()
    {
        var all = new Dictionary<string, int>
        {
            [DungeonUpgrades.SwiftBoots] = DungeonTuning.WalkSpeedMaxLevel,
            [DungeonUpgrades.RapidFire] = DungeonTuning.RapidFireMaxLevel,
            [DungeonUpgrades.TwinShot] = DungeonTuning.TwinShotMaxLevel,
            [DungeonUpgrades.HeavyRounds] = DungeonTuning.HeavyRoundsMaxLevel,
            [DungeonUpgrades.Dash] = DungeonTuning.DashMaxLevel,
            [DungeonUpgrades.DeepLungs] = DungeonTuning.DeepLungsMaxLevel,
            [DungeonUpgrades.IronSkin] = DungeonTuning.IronSkinMaxLevel,
        };

        Assert.Empty(DungeonUpgrades.DrawChoices(all, new Random(5)));
    }

    [Fact]
    public void Run_time_accumulates_while_running_only()
    {
        var game = NewGame();

        // A few seconds of fleeing (the walk outruns the chase) accumulate live seconds —
        // long flee runs along walls get intercepted, which is the game punishing
        // cornering, not a clock defect; the semantics pin short and exact instead.
        for (var i = 0; i < 180; i++)
            game.Update(DungeonTestPlay.Dt, DungeonTestPlay.FleeOneFrame(game));
        Assert.InRange(game.RunTimeSeconds, 2.9f, 3.1f);

        // The level-up pause stops the clock.
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);
        var paused = game.RunTimeSeconds;
        for (var i = 0; i < 60; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 1f, Dash: true));
        Assert.Equal(paused, game.RunTimeSeconds, 3f);

        // Choosing resumes it.
        game.ChooseUpgrade(0);
        for (var i = 0; i < 60; i++)
            game.Update(DungeonTestPlay.Dt, DungeonTestPlay.FleeOneFrame(game));
        Assert.True(game.RunTimeSeconds > paused);
    }

    [Fact]
    public void Going_down_ends_the_run_instead_of_resetting()
    {
        var game = NewGame();

        var frame = DungeonTestPlay.FightUntilDown(game);

        Assert.True(frame.PlayerDown);
        Assert.Equal(DungeonPhase.RunOver, game.Phase);
        Assert.Equal(0, game.PlayerHealth);

        // The run-over world ignores movement input entirely.
        var (px, py) = (game.PlayerX, game.PlayerY);
        for (var i = 0; i < 30; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 1f, Dash: true));
        Assert.Equal(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
    }

    [Fact]
    public void The_next_run_resets_the_world_but_keeps_the_upgrades()
    {
        var game = NewGame();

        // Earn one upgrade, then lose the run.
        DungeonTestPlay.KillUntilScore(game, DungeonTuning.FirstUpgradeThreshold);
        var chosen = game.PendingChoices[0].Name;
        game.ChooseUpgrade(0);
        DungeonTestPlay.FightUntilDown(game);
        Assert.Equal(DungeonPhase.RunOver, game.Phase);

        var timeAtEnd = game.RunTimeSeconds;
        game.StartRun();

        Assert.Equal(DungeonPhase.Running, game.Phase);
        Assert.Equal(DungeonTuning.WorldWidth / 2f, game.PlayerX);
        Assert.Equal(DungeonTuning.WorldHeight / 2f, game.PlayerY);
        Assert.Equal(0, game.Score);
        Assert.Equal(DungeonTuning.FirstUpgradeThreshold, game.NextUpgradeThreshold);
        Assert.Equal(0f, game.RunTimeSeconds, 3f);
        Assert.True(timeAtEnd > 0f, "the ended run must have survived some time");
        Assert.Equal(DungeonTuning.EnemyCount, game.Enemies.Count);

        // The meta-progression: the chosen upgrade carries into the next run (#293).
        Assert.Equal(1, game.UpgradeLevels[chosen]);
        switch (chosen)
        {
            case DungeonUpgrades.SwiftBoots:
                Assert.Equal(DungeonTuning.WalkSpeed * (1f + DungeonTuning.WalkSpeedGainPerLevel), game.EffectiveWalkSpeed, 2f);
                break;
            case DungeonUpgrades.RapidFire:
                Assert.Equal(DungeonTuning.FireIntervalSeconds * (1f - DungeonTuning.RapidFireReductionPerLevel), game.EffectiveFireInterval, 3f);
                break;
            case DungeonUpgrades.TwinShot:
                Assert.Equal(2, game.EffectiveBulletCount);
                break;
            case DungeonUpgrades.HeavyRounds:
                Assert.Equal(DungeonTuning.BulletDamage + 1, game.EffectiveBulletDamage);
                break;
            case DungeonUpgrades.Dash:
                Assert.True(game.DashUnlocked);
                break;
            case DungeonUpgrades.DeepLungs:
                Assert.Equal(DungeonTuning.DashCooldownSeconds * (1f - DungeonTuning.DeepLungsReductionPerLevel), game.EffectiveDashCooldown, 3f);
                break;
            case DungeonUpgrades.IronSkin:
                Assert.Equal(DungeonTuning.PlayerMaxHealth + DungeonTuning.IronSkinHealthPerLevel, game.EffectiveMaxHealth);
                break;
        }
    }

    [Fact]
    public void Swift_boots_moves_the_player_faster()
    {
        var game = NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.SwiftBoots);

        // Settle whatever dash was mid-burst when the menu opened, then walk right and read
        // the fastest full frame (wall-clamped and frozen frames read zero; the open floor
        // reads the top speed).
        DungeonTestPlay.PlayIdle(game, 30);
        var maxSpeed = 0f;
        var walk = new DungeonInput(1f, 0f, Dash: false);
        for (var i = 0; i < 120; i++)
        {
            var (x0, y0) = (game.PlayerX, game.PlayerY);
            game.Update(DungeonTestPlay.Dt, walk);
            var frame = MathF.Abs(game.PlayerX - x0) / DungeonTestPlay.Dt;
            maxSpeed = MathF.Max(maxSpeed, frame);
        }

        Assert.True(game.EffectiveWalkSpeed > DungeonTuning.WalkSpeed, "Swift Boots must raise the walk speed");
        Assert.Equal(game.EffectiveWalkSpeed, maxSpeed, 0.5f);
    }
}
