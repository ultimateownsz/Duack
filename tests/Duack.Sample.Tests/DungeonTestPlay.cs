using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Tests;

/// <summary>
/// Shared play helpers for the dungeon pins: steering the player at a chaser and killing it
/// with a dash is the move every juice pin needs, so it lives once here (#286).
/// </summary>
internal static class DungeonTestPlay
{
    public const float Dt = 1f / 60f;

    /// <summary>
    /// Plays the player toward <see cref="DungeonController.Enemies"/>[0] and dashes through
    /// it once close enough, up to <paramref name="maxFrames"/>, returning how many enemies
    /// died. A realistic playthrough: the chaser comes to meet the dash.
    /// </summary>
    public static int DashKillNearest(DungeonController game, int maxFrames = 900)
    {
        var before = game.Enemies.Count;
        for (var frame = 0; frame < maxFrames && game.Enemies.Count == before; frame++)
        {
            var enemy = game.Enemies[0];
            var dx = enemy.X - game.PlayerX;
            var dy = enemy.Y - game.PlayerY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001f)
                continue;

            var dash = dist < 60f && !game.PlayerDashing && !game.PlayerInvulnerable;
            game.Update(Dt, new DungeonInput(dx / dist, dy / dist, dash));
        }
        return before - game.Enemies.Count;
    }

    /// <summary>Walks the player into the nearest chaser until it lands one contact hit.</summary>
    public static DungeonFrame WalkIntoContactHit(DungeonController game, int maxFrames = 900)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            var enemy = game.Enemies[0];
            var dx = enemy.X - game.PlayerX;
            var dy = enemy.Y - game.PlayerY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001f)
                continue;
            var frameResult = game.Update(Dt, new DungeonInput(dx / dist, dy / dist, Dash: false));
            if (frameResult.PlayerHit || frameResult.PlayerDown)
                return frameResult;
        }
        return default;
    }
}
