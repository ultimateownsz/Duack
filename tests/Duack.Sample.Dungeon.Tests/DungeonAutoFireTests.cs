using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the default automatic gun: it fires on its authored interval without held fire and
/// turns itself at the nearest chaser, manual aim overrides the auto-aim while it is fed,
/// and turning auto-fire off returns the gun to held-fire-only (#171's shoot-em-up loop).
/// </summary>
public class DungeonAutoFireTests
{
    [Fact]
    public void Auto_fire_is_on_by_default()
    {
        Assert.True(DungeonTestPlay.NewGame().AutoFire);
    }

    [Fact]
    public void The_gun_fires_on_its_own_without_held_fire()
    {
        var game = DungeonTestPlay.NewGame();

        // Stand still, never shoot: a bullet must leave within one authored fire interval.
        var idle = new DungeonInput(0f, 0f, Dash: false);
        var frames = 0;
        while (game.Bullets.Count == 0 && frames < 1000)
        {
            game.Update(DungeonTestPlay.Dt, idle);
            frames++;
        }

        Assert.True(frames <= DungeonTuning.FireIntervalSeconds / DungeonTestPlay.Dt + 2,
            "the gun must fire without held fire inside one fire interval");
    }

    [Fact]
    public void Auto_aim_turns_the_gun_at_the_nearest_chaser()
    {
        var game = DungeonTestPlay.NewGame();

        // No aim input: after a moment the aim points at the nearest chaser.
        for (var i = 0; i < 30; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));

        DungeonEnemy nearest = null!;
        var best = float.MaxValue;
        foreach (var enemy in game.Enemies)
        {
            var dx = enemy.X - game.PlayerX;
            var dy = enemy.Y - game.PlayerY;
            var d = dx * dx + dy * dy;
            if (d < best)
            {
                best = d;
                nearest = enemy;
            }
        }

        var length = MathF.Sqrt(best);
        var dot = game.AimX * ((nearest.X - game.PlayerX) / length)
                + game.AimY * ((nearest.Y - game.PlayerY) / length);
        Assert.True(dot > 0.99f, "the aim must sit on the nearest chaser");
    }

    [Fact]
    public void Manual_aim_overrides_the_auto_aim()
    {
        var game = DungeonTestPlay.NewGame();

        // Fed aim wins for as long as it is fed, whatever the nearest chaser does.
        var aim = new DungeonInput(0f, 0f, AimX: 0f, AimY: -1f, Dash: false);
        for (var i = 0; i < 30; i++)
            game.Update(DungeonTestPlay.Dt, aim);

        Assert.Equal(0f, game.AimX, 3f);
        Assert.Equal(-1f, game.AimY, 3f);
    }

    [Fact]
    public void Auto_fire_off_returns_to_held_fire()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;

        // No fire, no bullets.
        var idle = new DungeonInput(0f, 0f, Dash: false);
        for (var i = 0; i < 120; i++)
            game.Update(DungeonTestPlay.Dt, idle);
        Assert.Empty(game.Bullets);

        // Held fire fires.
        var shoot = new DungeonInput(0f, 0f, Shoot: true, Dash: false);
        game.Update(DungeonTestPlay.Dt, shoot);
        Assert.NotEmpty(game.Bullets);
    }
}
