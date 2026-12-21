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

    /// <summary>
    /// Plays until the score reaches <paramref name="targetScore"/>: approach the nearest
    /// chaser and dash through it, but back off first when another chaser is close enough
    /// to interrupt, so a long grind does not wear the player down. Stops at the level-up
    /// pause (the menu is the caller's business).
    /// </summary>
    public static void KillUntilScore(DungeonController game, float targetScore, int maxFrames = 20000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase != DungeonPhase.Running || game.Score >= targetScore)
                return;
            var input = PlayOneFrame(game);
            if (input is null)
                return;
            game.Update(Dt, input.Value);
        }
    }

    /// <summary>Plays until the run ends (third contact hit). Buys through level-up pauses.</summary>
    public static DungeonFrame FightUntilDown(DungeonController game, int maxFrames = 20000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
                return default;
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                game.ChooseUpgrade(0);
                continue;
            }
            var input = PlayOneFrame(game);
            if (input is null)
                continue;
            var frameResult = game.Update(Dt, input.Value);
            if (frameResult.PlayerDown)
                return frameResult;
        }
        return default;
    }

    /// <summary>Keeps playing until the named upgrade has been bought (level-ups happen on the way).</summary>
    public static void PurchaseUpgrade(DungeonController game, string name, int maxFrames = 40000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
                return;
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                var choices = game.PendingChoices;
                for (var slot = 0; slot < choices.Count; slot++)
                {
                    if (choices[slot].Name == name)
                    {
                        game.ChooseUpgrade(slot);
                        return;
                    }
                }
                game.ChooseUpgrade(0);
                continue;
            }
            var input = PlayOneFrame(game);
            if (input is null)
                continue;
            game.Update(Dt, input.Value);
        }
    }

    /// <summary>Public for the debug trace only; the pins go through PlayOneFrame.</summary>
    public static DungeonInput PlayOneFrameForTrace(DungeonController game) => PlayOneFrame(game) ?? new DungeonInput(0f, 0f, Dash: false);

    /// <summary>One frame of pure retreat: away from the pack's center of mass, sliding along walls.</summary>
    public static DungeonInput FleeOneFrame(DungeonController game)
    {
        if (game.Enemies.Count == 0)
            return new DungeonInput(0f, 0f, Dash: false);
        var centerX = 0f;
        var centerY = 0f;
        foreach (var candidate in game.Enemies)
        {
            centerX += candidate.X;
            centerY += candidate.Y;
        }
        centerX /= game.Enemies.Count;
        centerY /= game.Enemies.Count;

        var rdx = game.PlayerX - centerX;
        var rdy = game.PlayerY - centerY;
        if (game.PlayerX < 150f) rdx = MathF.Max(rdx, 0f);
        if (game.PlayerX > DungeonTuning.WorldWidth - 150f) rdx = MathF.Min(rdx, 0f);
        if (game.PlayerY < 150f) rdy = MathF.Max(rdy, 0f);
        if (game.PlayerY > DungeonTuning.WorldHeight - 150f) rdy = MathF.Min(rdy, 0f);
        var length = MathF.Sqrt(rdx * rdx + rdy * rdy);
        if (length <= 0.001f)
        {
            // Cornered: run along the wall that has the more room, the only escape that
            // does not walk back into the pack.
            if (game.PlayerX < DungeonTuning.WorldWidth / 2f) rdx = 1f; else rdx = -1f;
            rdy = 0f;
            length = 1f;
        }
        return new DungeonInput(rdx / length, rdy / length, Dash: false);
    }

    /// <summary>Idle frames: neutral input, so dashes burn out and the freeze drains.</summary>
    public static void PlayIdle(DungeonController game, int frames)
    {
        for (var i = 0; i < frames; i++)
            game.Update(Dt, new DungeonInput(0f, 0f, Dash: false));
    }

    /// <summary>
    /// One frame of survivor play: kite — while the dash is not ready, or while any chaser
    /// besides the nearest is too close, back off from the pack's center of mass (which
    /// drives toward open space, unlike a reactive away-from-nearest retreat that corners);
    /// once the dash is ready and the target is isolated, approach and dash through it.
    /// Null when no chaser exists to fight.
    /// </summary>
    private static DungeonInput? PlayOneFrame(DungeonController game)
    {
        if (game.Enemies.Count == 0)
            return null;

        DungeonEnemy target = game.Enemies[0];
        var best = float.MaxValue;
        var centerX = 0f;
        var centerY = 0f;
        foreach (var candidate in game.Enemies)
        {
            var cdx = candidate.X - game.PlayerX;
            var cdy = candidate.Y - game.PlayerY;
            var d = cdx * cdx + cdy * cdy;
            if (d < best)
            {
                best = d;
                target = candidate;
            }
            centerX += candidate.X;
            centerY += candidate.Y;
        }
        centerX /= game.Enemies.Count;
        centerY /= game.Enemies.Count;

        var isolated = true;
        foreach (var other in game.Enemies)
        {
            if (ReferenceEquals(other, target))
                continue;
            var odx = other.X - game.PlayerX;
            var ody = other.Y - game.PlayerY;
            if (odx * odx + ody * ody < 130f * 130f)
                isolated = false;
        }

        if (!game.DashReady || !isolated)
        {
            var rdx = game.PlayerX - centerX;
            var rdy = game.PlayerY - centerY;
            // Slide along a wall instead of pushing into it: a cornered kiter dies.
            if (game.PlayerX < 150f)
                rdx = MathF.Max(rdx, 0f);
            if (game.PlayerX > DungeonTuning.WorldWidth - 150f)
                rdx = MathF.Min(rdx, 0f);
            if (game.PlayerY < 150f)
                rdy = MathF.Max(rdy, 0f);
            if (game.PlayerY > DungeonTuning.WorldHeight - 150f)
                rdy = MathF.Min(rdy, 0f);
            var length = MathF.Sqrt(rdx * rdx + rdy * rdy);
            if (length > 0.001f)
                return new DungeonInput(rdx / length, rdy / length, Dash: false);
        }

        var dx = target.X - game.PlayerX;
        var dy = target.Y - game.PlayerY;
        var dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist < 0.001f)
            return new DungeonInput(0f, 0f, Dash: false);
        var dash = dist < 90f && !game.PlayerDashing && !game.PlayerInvulnerable;
        return new DungeonInput(dx / dist, dy / dist, dash);
    }
}
