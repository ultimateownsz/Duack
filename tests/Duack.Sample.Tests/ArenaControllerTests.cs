using System;
using System.Linq;
using Duack.Sample.HoardArena;

namespace Duack.Sample.Tests;

/// <summary>
/// Headless pins for the hoarde arena's wave lifecycle (#274): spawn wave, enemies take
/// damage and die, the last kill clears the wave, and the next wave spawns after an
/// authored delay. The wave-clear/next-wave seam (<see cref="ArenaFrame.WaveCleared"/> /
/// <see cref="ArenaFrame.WaveSpawned"/>) is pinned explicitly because the
/// gameplay-driven mix states (#171) will ride those events. Also pins player shooting
/// (cooldown-gated, one bullet per shot), enemy health, and points.
/// </summary>
public class ArenaControllerTests
{
    private const float Dt = 1f / 60f;

    [Fact]
    public void A_fresh_arena_starts_on_wave_one_with_the_authored_enemy_count()
    {
        var arena = new ArenaController();

        Assert.Equal(ArenaPhase.WaveActive, arena.Phase);
        Assert.Equal(1, arena.Wave);
        Assert.Equal(ArenaController.EnemiesPerWave(1), arena.Enemies.Count);
        Assert.Equal(0, arena.Score);
        Assert.Empty(arena.Bullets);

        // Authored spawn pattern: enemies spread evenly across the top edge.
        for (var i = 0; i < arena.Enemies.Count; i++)
        {
            var expectedX = (i + 1) * ArenaController.ArenaWidth / (arena.Enemies.Count + 1);
            Assert.Equal(expectedX, arena.Enemies[i].X, precision: 3);
            Assert.Equal(ArenaController.EnemySpawnY, arena.Enemies[i].Y, precision: 3);
            Assert.Equal(ArenaController.EnemyMaxHealth, arena.Enemies[i].Health);
        }
    }

    [Fact]
    public void Shooting_is_cooldown_gated_one_bullet_per_shot()
    {
        var arena = new ArenaController();

        var shot = arena.Update(Dt, new ArenaInput(0, 0, Shoot: true));
        Assert.Equal(ArenaController.ShootCue, shot.Sfx);
        Assert.Single(arena.Bullets);

        // Inside the cooldown a held trigger fires nothing more.
        var held = arena.Update(ArenaController.FireCooldownSeconds / 2, new ArenaInput(0, 0, Shoot: true));
        Assert.Null(held.Sfx);
        Assert.Single(arena.Bullets);

        // Past the cooldown the same held trigger fires again.
        arena.Update(ArenaController.FireCooldownSeconds, new ArenaInput(0, 0, Shoot: true));
        Assert.Equal(2, arena.Bullets.Count);
    }

    [Fact]
    public void Releasing_the_trigger_stops_firing()
    {
        var arena = new ArenaController();

        arena.Update(Dt, new ArenaInput(0, 0, Shoot: true));
        var released = arena.Update(ArenaController.FireCooldownSeconds, new ArenaInput(0, 0, Shoot: false));

        Assert.Null(released.Sfx);
        Assert.Single(arena.Bullets);
    }

    [Fact]
    public void Bullets_travel_upward_from_the_player()
    {
        var arena = new ArenaController();

        arena.Update(Dt, new ArenaInput(0, 0, Shoot: true));
        var bullet = Assert.Single(arena.Bullets);
        Assert.Equal(arena.PlayerX, bullet.X, precision: 3);
        var yAtSpawn = bullet.Y;

        arena.Update(Dt, new ArenaInput(0, 0, Shoot: false));
        Assert.True(arena.Bullets[0].Y < yAtSpawn - ArenaController.BulletSpeed * Dt * 0.5f);
    }

    [Fact]
    public void Player_movement_moves_and_clamps_to_the_arena()
    {
        var arena = new ArenaController();

        arena.Update(100f, new ArenaInput(-1f, 0, Shoot: false));
        Assert.Equal(ArenaController.PlayerHalf, arena.PlayerX, precision: 3); // clamped at the left edge

        arena.Update(Dt, new ArenaInput(1f, 0, Shoot: false));
        Assert.True(arena.PlayerX > ArenaController.PlayerHalf);

        arena.Update(100f, new ArenaInput(1f, 1f, Shoot: false));
        Assert.Equal(ArenaController.ArenaWidth - ArenaController.PlayerHalf, arena.PlayerX, precision: 3); // clamped at the right edge
        Assert.Equal(ArenaController.ArenaHeight - ArenaController.PlayerHalf, arena.PlayerY, precision: 3);
    }

    [Fact]
    public void An_enemy_takes_enemy_max_health_hits_to_die()
    {
        var arena = new ArenaController();
        var startCount = arena.Enemies.Count;

        // First bullet connects: one enemy is damaged but survives.
        var damaged = DriveUntil(arena, a => a.Enemies.FirstOrDefault(e => e.Health < ArenaController.EnemyMaxHealth));
        Assert.NotNull(damaged);
        Assert.Equal(startCount, arena.Enemies.Count); // survived
        Assert.Equal(ArenaController.EnemyMaxHealth - 1, damaged.Health);

        // Holding fire finishes it: the count drops by exactly one.
        DriveUntil(arena, a => a.Enemies.Count < startCount);
        Assert.Equal(startCount - 1, arena.Enemies.Count);
    }

    [Fact]
    public void Every_kill_awards_points()
    {
        var arena = new ArenaController();

        KillAll(arena);

        Assert.Equal(ArenaController.EnemiesPerWave(1) * ArenaController.PointsPerKill, arena.Score);
    }

    [Fact]
    public void The_last_kill_clears_the_wave_exactly_once()
    {
        var arena = new ArenaController();
        var clearedSeen = 0;

        while (arena.Enemies.Count > 0)
        {
            var frame = Step(arena);
            if (frame.WaveCleared)
                clearedSeen++;
            else
                Assert.False(arena.Phase == ArenaPhase.WaveClear && clearedSeen == 0);
        }

        Assert.Equal(1, clearedSeen); // fired on the last kill only, never before
        Assert.Equal(ArenaPhase.WaveClear, arena.Phase);

        // The clear frame left the authored delay standing; later frames do not re-fire it.
        var after = arena.Update(Dt, default);
        Assert.False(after.WaveCleared);
        Assert.Equal(ArenaPhase.WaveClear, arena.Phase);
        Assert.Equal(ArenaController.WaveClearDelaySeconds - Dt, arena.WaveClearCountdown, precision: 3);
    }

    [Fact]
    public void The_next_wave_spawns_only_after_the_authored_delay()
    {
        var arena = new ArenaController();
        KillAll(arena);
        Assert.Equal(ArenaPhase.WaveClear, arena.Phase);

        // Not yet: ticking most of the delay spawns nothing.
        var early = arena.Update(ArenaController.WaveClearDelaySeconds / 2, default);
        Assert.False(early.WaveSpawned);
        Assert.Equal(ArenaPhase.WaveClear, arena.Phase);
        Assert.Equal(1, arena.Wave);

        // Crossing the rest of the delay spawns the next wave, with its authored spawn cue.
        var spawned = arena.Update(ArenaController.WaveClearDelaySeconds / 2 + Dt, default);
        Assert.True(spawned.WaveSpawned);
        Assert.Equal(ArenaController.WaveSpawnCue, spawned.Sfx);
        Assert.Equal(2, arena.Wave);
        Assert.Equal(ArenaPhase.WaveActive, arena.Phase);
        Assert.Equal(ArenaController.EnemiesPerWave(2), arena.Enemies.Count);
        Assert.Equal(ArenaController.EnemiesPerWave(2), arena.EnemiesRemaining);

        // The spawn frame is one-shot: the next frame carries no spawn.
        var settled = arena.Update(Dt, default);
        Assert.False(settled.WaveSpawned);
    }

    [Fact]
    public void Waves_keep_looping_with_growing_enemy_counts()
    {
        var arena = new ArenaController();

        for (var wave = 1; wave <= 3; wave++)
        {
            Assert.Equal(wave, arena.Wave);
            Assert.Equal(ArenaController.EnemiesPerWave(wave), arena.Enemies.Count);
            KillAll(arena);
            DriveUntil(arena, a => a.Wave == wave + 1 && a.Phase == ArenaPhase.WaveActive);
        }
    }

    /// <summary>One fixed tick aimed at the nearest enemy, trigger held.</summary>
    private static ArenaFrame Step(ArenaController arena)
    {
        if (arena.Enemies.Count == 0)
            return arena.Update(Dt, default);

        // Slide toward the nearest enemy's column; the homing enemies close the rest.
        var target = arena.Enemies
            .OrderBy(e => e.Y)
            .First();
        var moveX = Math.Clamp((target.X - arena.PlayerX) / 10f, -1f, 1f);
        return arena.Update(Dt, new ArenaInput(moveX, 0, Shoot: true));
    }

    private static void KillAll(ArenaController arena)
    {
        for (var i = 0; i < 4000 && arena.Enemies.Count > 0; i++)
            Step(arena);
        Assert.Empty(arena.Enemies);
    }

    /// <summary>Steps until the predicate holds and returns the enemy the predicate matched.</summary>
    private static ArenaEnemy? DriveUntil(ArenaController arena, Func<ArenaController, ArenaEnemy?> predicate)
    {
        for (var i = 0; i < 4000; i++)
        {
            Step(arena);
            var match = predicate(arena);
            if (match is not null)
                return match;
        }
        throw new InvalidOperationException("the driven condition never held");
    }

    private static void DriveUntil(ArenaController arena, Func<ArenaController, bool> predicate)
    {
        for (var i = 0; i < 4000; i++)
        {
            if (predicate(arena))
                return;
            Step(arena);
        }
        throw new InvalidOperationException("the driven condition never held");
    }
}
