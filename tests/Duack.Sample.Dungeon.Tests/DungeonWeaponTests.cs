using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the starting gun (#296): held fire spawns aim-driven bullets behind a cooldown
/// gate, bullets damage and kill chasers, the shot juice kicks the camera, dash stays
/// locked until bought, and the weapon upgrades show in the effective stats.
/// </summary>
public class DungeonWeaponTests
{
    private const float Dt = DungeonTestPlay.Dt;

    private static DungeonSetup NewGame() => new(new Random(1234));

    [Fact]
    public void Held_fire_spawns_one_bullet_per_cooldown_gate()
    {
        var game = NewGame();
        var shoot = new DungeonInput(0f, 0f, AimX: 1f, AimY: 0f, Shoot: true);

        game.Update(Dt, shoot);
        Assert.Single(game.Bullets);

        // Holding fire does not stream: the gate holds for the authored interval.
        game.Update(Dt, shoot);
        game.Update(Dt, shoot);
        Assert.Single(game.Bullets);

        for (var i = 0; i < (int)(DungeonTuning.FireIntervalSeconds / Dt) + 2; i++)
            game.Update(Dt, shoot);
        Assert.Equal(2, game.Bullets.Count);
    }

    [Fact]
    public void The_aim_controls_the_shot_direction()
    {
        var game = NewGame();
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 0f, AimY: -1f, Shoot: true));

        // The bullet travels straight up from the player.
        var bullet = game.Bullets[0];
        var (x0, y0) = (bullet.X, bullet.Y);
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 0f, AimY: -1f, Shoot: false));
        Assert.Equal(x0, game.Bullets[0].X, 2f);
        Assert.True(game.Bullets[0].Y < y0, "an upward aim must send the bullet up");
        Assert.Equal(DungeonTuning.BulletSpeed, (y0 - game.Bullets[0].Y) / Dt, 0.5f);
    }

    [Fact]
    public void The_aim_persists_when_the_cursor_stops_moving()
    {
        var game = NewGame();
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 0f, AimY: -1f, Shoot: true));

        // A zero aim vector (cursor on the player, or no stick) keeps the last aim.
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 0f, AimY: 0f, Shoot: true));
        Assert.Single(game.Bullets); // gate held: no second shot
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 0f, AimY: 0f, Shoot: false));
        var bullet = game.Bullets[0];
        var y0 = bullet.Y;
        game.Update(Dt, new DungeonInput(0f, 0f));
        Assert.True(game.Bullets[0].Y < y0, "the last aim must carry");
    }

    [Fact]
    public void Bullets_damage_chasers_before_the_kill()
    {
        var game = NewGame();
        DungeonTestPlay.ShootUntilHealthDrops(game);

        // A 2-HP chaser survives the first bullet with one less heart.
        Assert.Contains(game.Enemies, e => e.Health == DungeonTuning.EnemyMaxHealth - 1);
        Assert.Equal(0, game.Score);
    }

    [Fact]
    public void A_shot_kill_awards_points_and_freezes_the_world()
    {
        var game = NewGame();
        var kills = DungeonTestPlay.ShootKillNearest(game);

        Assert.True(kills >= 1);
        Assert.Equal(DungeonTuning.PointsPerKill * game.Kills, game.Score);
        Assert.Equal(DungeonTuning.HitStopSeconds, game.FreezeRemaining, 3f);
    }

    [Fact]
    public void A_shot_kicks_the_camera_and_sparks_the_muzzle()
    {
        var game = NewGame();
        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 1f, AimY: 0f, Shoot: true));

        Assert.Equal(DungeonTuning.ShotShake, game.ShakeMagnitude, 2f);
        Assert.True(game.Particles.Count >= DungeonTuning.MuzzleBurstCount, "each shot must spark the muzzle");
    }

    [Fact]
    public void Dash_stays_locked_until_it_is_bought()
    {
        var game = NewGame();
        var dash = new DungeonInput(1f, 0f, Dash: true);
        for (var i = 0; i < 30; i++)
            game.Update(Dt, dash);

        Assert.False(game.PlayerDashing);
        Assert.False(game.DashUnlocked);
    }

    [Fact]
    public void Buying_dash_unlocks_it()
    {
        var game = DungeonTestPlay.NewDashingGame();

        Assert.True(game.DashUnlocked);
        game.Update(Dt, new DungeonInput(1f, 0f, Dash: true));
        Assert.True(game.PlayerDashing);
    }

    [Fact]
    public void Rapid_fire_shortens_the_fire_interval()
    {
        var game = NewGame();
        Assert.Equal(DungeonTuning.FireIntervalSeconds, game.EffectiveFireInterval, 3f);

        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.RapidFire);
        Assert.Equal(DungeonTuning.FireIntervalSeconds * (1f - DungeonTuning.RapidFireReductionPerLevel),
            game.EffectiveFireInterval, 3f);
    }

    [Fact]
    public void Twin_shot_fires_the_extra_bullet()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.Equal(1, game.EffectiveBulletCount);

        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.TwinShot);
        Assert.Equal(2, game.EffectiveBulletCount);

        // The pin counts one clean volley: auto-fire off, the sky emptied of the grind's
        // shots, and the player clear of the pack — a bullet spent the same frame it spawns
        // (point-blank contact is ~36 units) would break the count, so the flee only needs
        // past-contact clearance, and it needs it while the run lives: an unarmed flee
        // against a dense wave is a death march, not a setup.
        game.AutoFire = false;
        DungeonTestPlay.PlayIdle(game, 20);
        var cleared = false;
        for (var i = 0; i < 900 && !cleared; i++)
        {
            if (game.Phase != DungeonPhase.Running)
                break;
            cleared = game.Bullets.Count == 0 && DungeonTestPlay.NearestEnemyDistance(game) >= 60f;
            if (!cleared)
                game.Update(Dt, DungeonTestPlay.FleeOneFrame(game));
        }
        Assert.True(cleared && game.Phase == DungeonPhase.Running,
            $"the setup must reach a live, cleared field (phase {game.Phase}, nearest {DungeonTestPlay.NearestEnemyDistance(game):F0})");
        var before = game.Bullets.Count;
        Assert.Equal(0, before);

        game.Update(Dt, new DungeonInput(0f, 0f, AimX: 1f, AimY: 0f, Shoot: true));
        Assert.Equal(2, game.Bullets.Count);
    }

    [Fact]
    public void Heavy_rounds_double_taps_the_damage()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.Equal(DungeonTuning.BulletDamage, game.EffectiveBulletDamage);

        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.HeavyRounds);
        Assert.Equal(DungeonTuning.BulletDamage + 1, game.EffectiveBulletDamage);
    }
}
