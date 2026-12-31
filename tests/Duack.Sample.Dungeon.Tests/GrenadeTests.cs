using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the grenade upgrade (#345): a one-level shop card whose buy unlocks an
/// automatic cooldown-gated lob — the grenade throws itself on the authored cadence
/// once the card is owned, flying the authored distance along the player's facing.
/// </summary>
public class DungeonGrenadeTests
{
    private const float Dt = DungeonTestPlay.Dt;

    [Fact]
    public void A_bought_grenade_throws_a_gated_lob()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        game.Update(Dt, new DungeonInput());
        Assert.NotEmpty(game.GrenadesInFlight);
        Assert.True(game.GrenadeCooldownRemaining > 0f, "the throw must start the cooldown gate");

        // The flight runs the authored airtime, then the lane sits empty while the gate
        // burns: held idle input streams nothing until the cooldown has fully elapsed.
        var flightFrames = (int)MathF.Ceiling(DungeonTuning.GrenadeFlightSeconds / Dt);
        for (var i = 0; i < flightFrames; i++)
            game.Update(Dt, new DungeonInput());
        Assert.Empty(game.GrenadesInFlight);
        Assert.True(game.GrenadeCooldownRemaining > 0f);

        var gateFrames = (int)MathF.Ceiling(DungeonTuning.GrenadeCooldownSeconds / Dt);
        for (var i = 0; i < gateFrames; i++)
            game.Update(Dt, new DungeonInput());
        Assert.Equal(0f, game.GrenadeCooldownRemaining, 3f);

        // The gate elapsed: the next throw relaunches.
        game.Update(Dt, new DungeonInput());
        Assert.NotEmpty(game.GrenadesInFlight);
    }

    [Fact]
    public void The_burst_kills_exactly_the_enemies_inside_the_blast_radius()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The pack converges on the idle player; the lob flies the authored distance
        // along the +X facing and detonates there.
        DungeonTestPlay.PlayIdle(game, 420);

        var launchX = game.PlayerX;
        var detonationX = launchX + DungeonTuning.GrenadeThrowDistance;
        var detonationY = game.PlayerY;
        var launchCount = game.Enemies.Count;
        var expected = game.Enemies.Count(e =>
        {
            var dx = e.X - detonationX;
            var dy = e.Y - detonationY;
            return dx * dx + dy * dy <= DungeonTuning.GrenadeBlastRadius * DungeonTuning.GrenadeBlastRadius;
        });
        Assert.InRange(expected, 5, 8);

        game.Update(Dt, new DungeonInput());
        while (game.GrenadesInFlight.Count > 0)
            game.Update(Dt, new DungeonInput());

        Assert.Equal(expected, launchCount - game.Enemies.Count);
    }

    private static float Dist(float ax, float ay, float bx, float by)
    {
        var dx = ax - bx;
        var dy = ay - by;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
