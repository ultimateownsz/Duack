using System;
using System.Collections.Generic;
using System.Linq;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the upgrade pool and its effective stats (#296): points from kills, the shop's
/// offered choices excluding maxed and prerequisite-locked upgrades, every upgrade moving
/// its effective stat once bought, runs ending on going down, and the next run resetting
/// the world and the upgrades together. The between-wave shop flow itself (#171's thread)
/// is pinned in DungeonShopTests.
/// </summary>
public class DungeonUpgradeTests
{
    private static DungeonSetup NewGame() => new(new Random(1234));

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
    public void Every_upgrade_moves_its_effective_stat_once_bought()
    {
        foreach (var (spec, _) in DungeonUpgrades.Pool)
        {
            var game = DungeonTestPlay.NewGame();
            DungeonTestPlay.PurchaseUpgrade(game, spec.Name);
            Assert.True(game.UpgradeLevels.TryGetValue(spec.Name, out var level) && level == 1,
                $"{spec.Name} must be purchasable through the real flow");

            switch (spec.Name)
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
    }

    [Fact]
    public void Invalid_choice_slots_are_ignored()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");
        var choices = game.PendingChoices.ToList();

        game.ChooseUpgrade(-1);
        game.ChooseUpgrade(99);
        Assert.Equal(DungeonPhase.UpgradeChoice, game.Phase);
        Assert.Equal(choices, game.PendingChoices.ToList());

        // Choosing outside the shop is a no-op too.
        game.CloseUpgradeMenu();
        game.ChooseUpgrade(0);
        Assert.Equal(DungeonPhase.Running, game.Phase);
        Assert.Empty(game.UpgradeLevels);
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
            [DungeonUpgrades.Grenade] = DungeonTuning.GrenadeMaxLevel,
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
            [DungeonUpgrades.Grenade] = DungeonTuning.GrenadeMaxLevel,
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
            [DungeonUpgrades.Grenade] = DungeonTuning.GrenadeMaxLevel,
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
            [DungeonUpgrades.Grenade] = DungeonTuning.GrenadeMaxLevel,
        };

        Assert.Empty(DungeonUpgrades.DrawChoices(all, new Random(5)));
    }

    [Fact]
    public void Run_time_accumulates_while_running_only()
    {
        var game = NewGame();

        // The clock pins stand still with the gun quiet: auto-fire would reap the pack and
        // eat the clock in hit-stops, and a blind flee pins the player against a wall
        // inside the window. Standing at spawn accumulates the same live seconds with no
        // interference — the pack needs over four seconds to reach the player.
        game.AutoFire = false;
        for (var i = 0; i < 120; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));
        Assert.InRange(game.RunTimeSeconds, 1.9f, 2.1f);

        // The shop's pause stops the clock. The gun comes back on for the grind: downing
        // the quota is the only way the shop opens.
        game.AutoFire = true;
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.Phase == DungeonPhase.UpgradeChoice),
            "downing the first wave's quota must open the shop");
        var paused = game.RunTimeSeconds;
        for (var i = 0; i < 60; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 1f, Dash: true));
        Assert.Equal(paused, game.RunTimeSeconds, 3f);

        // Closing the shop resumes it.
        game.CloseUpgradeMenu();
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
    public void The_next_run_resets_the_world_and_the_upgrades()
    {
        var game = NewGame();

        // Earn one upgrade, then lose the run.
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.SwiftBoots);
        DungeonTestPlay.FightUntilDown(game);
        Assert.Equal(DungeonPhase.RunOver, game.Phase);

        game.StartRun();

        // The per-run reset: the world and the upgrade levels go back to zero together —
        // every run starts from the starting gun.
        Assert.Equal(DungeonPhase.Running, game.Phase);
        Assert.Equal(DungeonTuning.WorldWidth / 2f, game.PlayerX);
        Assert.Equal(DungeonTuning.WorldHeight / 2f, game.PlayerY);
        Assert.Equal(0, game.Score);
        Assert.Equal(0, game.Coins);
        Assert.Empty(game.UpgradeLevels);
        Assert.Equal(DungeonTuning.WalkSpeed, game.EffectiveWalkSpeed, 2f);
        Assert.Equal(DungeonTuning.FireIntervalSeconds, game.EffectiveFireInterval, 3f);
        Assert.Equal(DungeonTuning.EnemyCount, game.Enemies.Count);
    }

    [Fact]
    public void Swift_boots_moves_the_player_faster()
    {
        var game = NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.SwiftBoots);

        // Settle whatever the purchase grind left mid-burst, then walk right and read the
        // fastest full frame (wall-clamped and frozen frames read zero; the open floor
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
