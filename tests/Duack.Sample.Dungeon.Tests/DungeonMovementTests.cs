using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the dungeon walk layer: acceleration toward the authored top speed, deceleration
/// back to rest, and the world bounds — never an instant velocity (#286).
/// </summary>
public class DungeonMovementTests
{
    private const float Dt = 1f / 60f;

    /// <summary>The movement layer's pins walk with the gun quiet: auto-fire would reap the
    /// pack, roll a wave mid-walk, and pause the world under the pin's feet.</summary>
    private static DungeonSetup NewGame() => new(new Random(1234)) { AutoFire = false };

    /// <summary>Speed in world units per second, read from the position delta of one step.</summary>
    private static float Speed(DungeonSetup game, in DungeonInput input)
    {
        var (x0, y0) = (game.PlayerX, game.PlayerY);
        game.Update(Dt, input);
        var dx = game.PlayerX - x0;
        var dy = game.PlayerY - y0;
        return MathF.Sqrt(dx * dx + dy * dy) / Dt;
    }

    [Fact]
    public void Player_spawns_centered_with_full_health()
    {
        var game = NewGame();

        Assert.Equal(DungeonTuning.WorldWidth / 2f, game.PlayerX);
        Assert.Equal(DungeonTuning.WorldHeight / 2f, game.PlayerY);
        Assert.Equal(DungeonTuning.PlayerMaxHealth, game.PlayerHealth);
    }

    [Fact]
    public void Walk_accelerates_toward_the_authored_top_speed()
    {
        var game = NewGame();
        var input = new DungeonInput(1f, 0f, Dash: false);

        // Not instant: one frame in, the player is still well below top speed.
        var early = Speed(game, input);
        Assert.InRange(early, 0f, DungeonTuning.WalkSpeed * 0.5f);

        // Settled: after two seconds of held input the top speed is the authored one.
        float late = 0f;
        for (var i = 0; i < 120; i++)
            late = Speed(game, input);
        Assert.Equal(DungeonTuning.WalkSpeed, late, 0.5f);
    }

    [Fact]
    public void Release_decelerates_back_to_rest()
    {
        // The pin is the player's decel, not the pack's reach: a chaser arriving inside
        // the window injects a knockback that reads as speed, so an attempt that took a
        // hit is discarded and the scenario replays on the next seed.
        for (var seed = 1234; seed < 1242; seed++)
        {
            var game = new DungeonSetup(new Random(seed)) { AutoFire = false };
            var input = new DungeonInput(1f, 0f, Dash: false);
            for (var i = 0; i < 120; i++)
                game.Update(Dt, input);

            // Let go: the authored decel bleeds the speed off in well under a second.
            var idle = new DungeonInput(0f, 0f, Dash: false);
            for (var i = 0; i < 30; i++)
                game.Update(Dt, idle);

            if (game.PlayerHealth < DungeonTuning.PlayerMaxHealth)
                continue; // a contact hit polluted the window; replay untouched

            var rest = Speed(game, idle);
            Assert.InRange(rest, 0f, 5f);
            return;
        }
        Assert.Fail("every attempt's window took a contact hit — the pack reaches a walking player too fast to pin the decel");
    }

    [Fact]
    public void The_player_stays_inside_the_world_bounds()
    {
        var game = NewGame();

        // Hold hard left, then hard up: the player clamps at the world edge, never past it.
        var left = new DungeonInput(-1f, 0f, Dash: false);
        for (var i = 0; i < 600; i++)
            game.Update(Dt, left);
        Assert.InRange(game.PlayerX, DungeonTuning.PlayerHalf, DungeonTuning.WorldWidth - DungeonTuning.PlayerHalf);

        var up = new DungeonInput(0f, -1f, Dash: false);
        for (var i = 0; i < 600; i++)
            game.Update(Dt, up);
        Assert.InRange(game.PlayerY, DungeonTuning.PlayerHalf, DungeonTuning.WorldHeight - DungeonTuning.PlayerHalf);
    }
}
