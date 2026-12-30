using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the chaser enemies: they close on the player, a dash through one kills it, contact
/// outside i-frames hurts with knockback, kills respawn after the authored delay, and going
/// down resets the player (#286).
/// </summary>
public class DungeonEnemyTests
{
    private static DungeonSetup NewGame() => new(new Random(1234));

    [Fact]
    public void The_world_spawns_the_authored_chaser_count()
    {
        var game = NewGame();
        Assert.Equal(DungeonTuning.EnemyCount, game.Enemies.Count);
    }

    [Fact]
    public void Chasers_close_on_the_player()
    {
        var game = NewGame();
        var enemy = game.Enemies[0];
        var start = Distance(game, enemy);

        for (var i = 0; i < 60; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));

        Assert.True(Distance(game, game.Enemies[0]) < start);
    }

    [Fact]
    public void Chasers_never_collapse_into_each_other()
    {
        var game = NewGame();

        // The collapse the pin answers: the chase walks each chaser to the player's exact
        // position, so a standing player collects the whole pack on one point (two contact
        // hits in, i-frames still re-arming). At that moment the un-separated field reads
        // as one blob — the pin demands the chasers hold their own ground around it. The
        // gun stays quiet: auto-fire would reap the pack before it ever piles up.
        game.AutoFire = false;
        var idle = new DungeonInput(0f, 0f, Dash: false);
        var guard = 0;
        while (game.PlayerHealth > 1 && game.Phase == DungeonPhase.Running && guard++ < 2000)
            game.Update(DungeonTestPlay.Dt, idle);
        Assert.True(game.PlayerHealth == 1, "the pack must have reached the player for the pin");
        Assert.Equal(DungeonPhase.Running, game.Phase);

        var minPair = float.MaxValue;
        for (var i = 0; i < game.Enemies.Count; i++)
            for (var j = i + 1; j < game.Enemies.Count; j++)
            {
                var dx = game.Enemies[j].X - game.Enemies[i].X;
                var dy = game.Enemies[j].Y - game.Enemies[i].Y;
                minPair = MathF.Min(minPair, MathF.Sqrt(dx * dx + dy * dy));
            }
        Assert.True(minPair >= DungeonTuning.EnemyRadius,
            $"chasers must hold their own ground: the closest pair sits at {minPair}, inside one radius");
    }

    [Fact]
    public void A_dash_through_an_enemy_kills_it()
    {
        var game = NewGame();

        var kills = DungeonTestPlay.DashKillNearest(game);

        Assert.True(kills >= 1, "dashing through a chaser must kill it");
        Assert.True(game.Kills >= kills);
    }

    [Fact]
    public void Killed_enemies_respawn_after_the_authored_delay()
    {
        var game = NewGame();
        DungeonTestPlay.DashKillNearest(game);
        Assert.True(game.Enemies.Count < game.WaveEnemyCount, "the kills must thin the field");

        // Past the respawn delays (kills land staggered, each restarting the countdown) the
        // field is back at the current wave's target strength. The gun stays quiet: auto-fire
        // would reap the respawning pack while the pin waits.
        game.AutoFire = false;
        for (var i = 0; i < 900 && game.Enemies.Count < game.WaveEnemyCount; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));

        Assert.Equal(game.WaveEnemyCount, game.Enemies.Count);
        // The newcomer spawned at least the authored distance away; the surviving chasers
        // have spent the delay converging on the player, so only the max distance pins it.
        var farthest = 0f;
        foreach (var enemy in game.Enemies)
            farthest = MathF.Max(farthest, Distance(game, enemy));
        Assert.True(farthest >= DungeonTuning.EnemySpawnMinPlayerDistance - 1f);
    }

    [Fact]
    public void Enemy_contact_hurts_the_player_outside_i_frames()
    {
        var game = NewGame();

        var frame = DungeonTestPlay.WalkIntoContactHit(game);

        Assert.True(frame.PlayerHit);
        Assert.Equal(DungeonTuning.PlayerMaxHealth - 1, game.PlayerHealth);
        Assert.True(game.PlayerInvulnerable);
    }

    [Fact]
    public void Contact_i_frames_prevent_repeat_damage()
    {
        var game = NewGame();
        DungeonTestPlay.WalkIntoContactHit(game);
        var afterFirst = game.PlayerHealth;

        // Stay put inside the i-frame window: the chaser overlapping the player cannot
        // stack damage until the window expires.
        for (var i = 0; i < (int)(DungeonTuning.PlayerHitIFrameSeconds * 0.5f / DungeonTestPlay.Dt); i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));

        Assert.Equal(afterFirst, game.PlayerHealth);
    }

    [Fact]
    public void Going_down_ends_the_run()
    {
        var game = NewGame();

        // One continuous play loop: walk into the nearest chaser whenever vulnerable, stand
        // still through the i-frames. Three contact hits down the player and end the run
        // (the survivors loop owns what happens next; #293). The gun stays quiet: auto-fire
        // would reap the pack before it can land the contact hits.
        game.AutoFire = false;
        DungeonFrame frame = default;
        for (var guard = 0; guard < 5000 && !frame.PlayerDown; guard++)
        {
            if (game.Enemies.Count == 0)
                continue;
            var enemy = game.Enemies[0];
            var dx = enemy.X - game.PlayerX;
            var dy = enemy.Y - game.PlayerY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            var input = game.PlayerInvulnerable || dist < 0.001f
                ? new DungeonInput(0f, 0f, Dash: false)
                : new DungeonInput(dx / dist, dy / dist, Dash: false);
            frame = game.Update(DungeonTestPlay.Dt, input);
        }

        Assert.True(frame.PlayerDown);
        Assert.Equal(DungeonPhase.RunOver, game.Phase);
        Assert.Equal(0, game.PlayerHealth);
    }

    private static float Distance(DungeonSetup game, DungeonEnemy enemy)
    {
        var dx = enemy.X - game.PlayerX;
        var dy = enemy.Y - game.PlayerY;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
