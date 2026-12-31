using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

// Scratch diagnostic — not a pin. Prints the flight's trace.
public class GrenadeDiagnostic
{
    public static void Run()
    {
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);
        Console.WriteLine($"player at launch: ({game.PlayerX}, {game.PlayerY})");
        Console.WriteLine($"enemies: {game.Enemies.Count}");
        game.Update(Dt, new DungeonInput(0f, 0f, Throw: true));
        foreach (var g in game.GrenadesInFlight)
            Console.WriteLine($"lob at launch: ({g.X}, {g.Y})");
        for (var i = 0; i < 30; i++)
            game.Update(Dt, new DungeonInput(0f, 0f));
        foreach (var g in game.GrenadesInFlight)
            Console.WriteLine($"lob after 30 frames: ({g.X}, {g.Y})");
        Console.WriteLine($"in flight: {game.GrenadesInFlight.Count}, cooldown: {game.GrenadeCooldownRemaining}");
    }

    private const float Dt = DungeonTestPlay.Dt;
}
