using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the wave rounds: the run starts on wave one, a wave lasts until its kill quota is
/// downed (progress reads the wave's kills against the quota), a wave rolls over by
/// escalating the field with extra chasers, the escalation caps, and a fresh run starts
/// the wave count over.
/// </summary>
public class DungeonWaveTests
{
    [Fact]
    public void The_run_starts_on_wave_one()
    {
        var game = DungeonTestPlay.NewGame();

        Assert.Equal(1, game.WaveNumber);
        Assert.Equal(0, game.WaveKills);
    }

    [Fact]
    public void The_wave_quota_is_the_authored_kill_count()
    {
        Assert.Equal(DungeonTuning.WaveKillQuota, DungeonTestPlay.NewGame().WaveKillQuota);
    }

    [Fact]
    public void The_wave_progress_reads_the_kills_against_the_quota()
    {
        var game = DungeonTestPlay.NewGame();

        Assert.True(DungeonTestPlay.ShootKillNearest(game) >= 1, "the gun must down a chaser");

        Assert.Equal(game.Kills, game.WaveKills);
        Assert.True(game.WaveKills < game.WaveKillQuota,
            "one kill must not roll the wave over before the quota is downed");
    }

    [Fact]
    public void A_wave_rolls_over_after_its_kill_quota()
    {
        var game = DungeonTestPlay.NewGame();

        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.WaveNumber >= 2),
            "the survivor bot must down the first wave's quota");
        Assert.Equal(2, game.WaveNumber);
        Assert.Equal(0, game.WaveKills);
    }

    [Fact]
    public void A_new_wave_spawns_its_extra_chasers()
    {
        var game = DungeonTestPlay.NewGame();

        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.WaveNumber >= 2),
            "the survivor bot must down the first wave's quota");

        Assert.Equal(DungeonTuning.EnemyCount + DungeonTuning.WaveEnemyCountStep, game.WaveEnemyCount);
        Assert.Equal(game.WaveEnemyCount, game.Enemies.Count);
    }

    [Fact]
    public void The_wave_field_target_is_capped()
    {
        Assert.Equal(DungeonTuning.WaveMaxEnemies, DungeonTuning.WaveEnemyCount(int.MaxValue));
    }

    [Fact]
    public void Starting_a_run_resets_the_wave()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.True(DungeonTestPlay.PlayUntil(game, g => g.WaveNumber >= 2),
            "the survivor bot must down the first wave's quota");

        game.StartRun();

        Assert.Equal(1, game.WaveNumber);
        Assert.Equal(0, game.WaveKills);
    }

    [Fact]
    public void Chasers_speed_up_with_each_wave_and_cap()
    {
        var game = DungeonTestPlay.NewGame();
        Assert.Equal(DungeonTuning.EnemySpeed, game.EffectiveEnemySpeed, 2f);

        Assert.Equal(DungeonTuning.EnemySpeed, DungeonTuning.WaveEnemySpeed(1), 2f);
        Assert.Equal(DungeonTuning.EnemySpeed * 1.1f, DungeonTuning.WaveEnemySpeed(2), 2f);
        Assert.True(DungeonTuning.WaveEnemySpeed(2) > DungeonTuning.WaveEnemySpeed(1),
            "each wave's chasers must be faster");
        Assert.Equal(DungeonTuning.EnemySpeed * DungeonTuning.EnemySpeedMaxScale,
            DungeonTuning.WaveEnemySpeed(int.MaxValue), 2f);
    }

    [Fact]
    public void Chasers_spawn_tougher_with_each_wave_and_cap()
    {
        // Each pair of waves adds a hit point to the fresh spawns, so the pack stops
        // getting obliterated on arrival; the toughness caps.
        Assert.Equal(DungeonTuning.EnemyMaxHealth, DungeonTuning.WaveEnemyHealth(1));
        Assert.Equal(DungeonTuning.EnemyMaxHealth + 1, DungeonTuning.WaveEnemyHealth(3));
        Assert.True(DungeonTuning.WaveEnemyHealth(5) > DungeonTuning.WaveEnemyHealth(3),
            "later waves' fresh spawns must be tougher");
        Assert.Equal(DungeonTuning.EnemyMaxHealthMax, DungeonTuning.WaveEnemyHealth(int.MaxValue));
    }

    [Fact]
    public void Fresh_spawns_land_just_outside_the_camera_view()
    {
        // The view is a CameraViewWidth x CameraViewHeight rectangle centered on the
        // player: anything closer than its half-diagonal would pop on-screen. The authored
        // spawn distance clears it, so a fresh chaser enters from off-screen instead of
        // popping in and dying in the open.
        var halfDiagonal = MathF.Sqrt(
            DungeonTuning.CameraViewWidth * DungeonTuning.CameraViewWidth / 4f +
            DungeonTuning.CameraViewHeight * DungeonTuning.CameraViewHeight / 4f);

        Assert.True(DungeonTuning.EnemySpawnMinPlayerDistance > halfDiagonal,
            "the spawn distance must clear the view's half-diagonal");
    }
}
