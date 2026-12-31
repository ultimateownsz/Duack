using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Shared play helpers for the dungeon pins: the survivor bot that grinds points safely
/// (shoot from range, kite the pack, dash through when armed), plus the targeted kill and
/// purchase loops every pin needs (#286, #293, #296).
/// </summary>
internal static class DungeonTestPlay
{
    public const float Dt = 1f / 60f;

    public static DungeonSetup NewGame(int seed = 1234) => new(new Random(seed));

    /// <summary>Public wrapper for debug traces; the pins go through PlayOneFrame.</summary>
    public static DungeonInput PlayOneFrameForTrace(DungeonSetup game) => PlayOneFrame(game);

    /// <summary>
    /// Sprints away from the pack — the gun live, auto-fire reaping while the player
    /// retreats — until the nearest chaser is past the given distance (250: no chaser can
    /// cross a pin's short window, and a denser field pins the player against walls before
    /// any larger gap opens), then goes quiet: auto-fire off while the in-flight bullets
    /// cull and the combat particles burn out, still retreating so the gap keeps opening.
    /// False when the run ended on the way.
    /// </summary>
    public static bool QuietField(DungeonSetup game, float quietDistance = 250f, int maxFrames = 20000)
    {
        game.AutoFire = true;
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                return false;
            if (NearestEnemyDistance(game) >= quietDistance)
                break;
            game.Update(Dt, FleeOneFrame(game));
        }
        if (game.Phase != DungeonPhase.Running)
            return false;

        game.AutoFire = false;
        for (var frame = 0; frame < 600; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                return false;
            if (game.Bullets.Count == 0 && game.Particles.Count == 0)
                return true;
            game.Update(Dt, FleeOneFrame(game));
        }
        return false;
    }

    /// <summary>
    /// A game with dash bought through the real upgrade flow, then a quiet field: the
    /// player sprints clear of the pack (no chaser near enough to reach a pin's short
    /// window), the sky drains, and the player faces +X with room to burst — the state the
    /// dash pins assume. With the per-run upgrade reset there is no clean-field shortcut
    /// through <see cref="DungeonSetup.StartRun"/> left, and by the time the random shop
    /// offer includes the dash the wave escalation has parked the field target far past
    /// what any bot can down faster than the respawn pump refills — a full "every survivor
    /// back at the spawn distance" clean is unwinnable there, so the pins ask only for the
    /// quiet window they actually need.
    ///
    /// <para>The grind is a real run, and attrition can end it before the dash is bought —
    /// a dead run is discarded, not returned: the attempt restarts on the next seed.</para>
    /// </summary>
    public static DungeonSetup NewDashingGame(int seed = 1234)
    {
        for (var attempt = 0; attempt < 8; attempt++)
        {
            var game = NewGame(seed + attempt);
            // Strictly the dash: the dash pins stage around the dash alone — a side-bought
            // grenade throws automatic bursts whose freezes land inside the pins' short
            // windows and steer the world under them (#357).
            PurchaseUpgrade(game, DungeonUpgrades.Dash, buyOnlyPreferred: true);
            if (game.Phase != DungeonPhase.Running || !game.DashUnlocked)
                continue;
            if (!QuietField(game))
                continue;

            // The sprint's wall clamp keeps the player off the walls, but the pins walk and
            // burst on X: make sure a rightward dash has room before handing over.
            var guard = 0;
            while (game.PlayerX > 1000f && guard++ < 2000 && game.Phase == DungeonPhase.Running)
                game.Update(Dt, new DungeonInput(-1f, 0f, Dash: false));
            if (game.Phase != DungeonPhase.Running)
                continue;

            // Burn the wall-walk's velocity, then face +X: the dash pins burst right and
            // expect the authored burst, not a stale facing.
            PlayIdle(game, 30);
            var right = new DungeonInput(1f, 0f, Dash: false);
            for (var i = 0; i < 20; i++)
                game.Update(Dt, right);
            return game;
        }
        throw new InvalidOperationException(
            "no live dashing run within 8 attempts — the bot's grind died every time; " +
            "check the difficulty tuning or the survivor bot before trusting the dash pins");
    }

    public static float NearestEnemyDistance(DungeonSetup game)
    {
        var nearest = float.MaxValue;
        foreach (var enemy in game.Enemies)
        {
            var dx = enemy.X - game.PlayerX;
            var dy = enemy.Y - game.PlayerY;
            nearest = MathF.Min(nearest, MathF.Sqrt(dx * dx + dy * dy));
        }
        return nearest;
    }

    /// <summary>
    /// Plays until the score reaches <paramref name="targetScore"/>: shoot from range, kite
    /// the pack, dash through when armed. Stops at the level-up pause (the menu is the
    /// caller's business).
    /// </summary>
    public static void KillUntilScore(DungeonSetup game, float targetScore, int maxFrames = 20000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase != DungeonPhase.Running || game.Score >= targetScore)
                return;
            var input = PlayOneFrame(game);
            game.Update(Dt, input);
        }
    }

    /// <summary>Plays until the run ends by walking into the chasers — deliberately no gun,
    /// no dash: contact damage is the only way to lose, and three hits end it. Auto-fire is
    /// off (the gun would otherwise reap the pack), and the shop closes unpaid when a wave
    /// rollover opens it on the way down.</summary>
    public static DungeonFrame FightUntilDown(DungeonSetup game, int maxFrames = 20000)
    {
        game.AutoFire = false;
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
                return default;
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                game.CloseUpgradeMenu();
                continue;
            }
            DungeonInput input;
            if (game.PlayerInvulnerable || game.Enemies.Count == 0)
            {
                input = new DungeonInput(0f, 0f, Dash: false);
            }
            else
            {
                var enemy = game.Enemies[0];
                var dx = enemy.X - game.PlayerX;
                var dy = enemy.Y - game.PlayerY;
                var dist = MathF.Sqrt(dx * dx + dy * dy);
                input = dist < 0.001f ? input = new DungeonInput(0f, 0f, Dash: false) : new DungeonInput(dx / dist, dy / dist, Dash: false);
            }
            var frameResult = game.Update(Dt, input);
            if (frameResult.PlayerDown)
                return frameResult;
        }
        return default;
    }

    /// <summary>Keeps playing until the named upgrade has been bought: shops open on wave
    /// rollovers on the way, affordable choices are bought (the target first — its
    /// prerequisite must be earnable), and the shop closes unpaid when nothing is
    /// affordable. A run-over is not the end of the grind: the offer lottery can outlive
    /// one run, so the next run starts (the survivors loop's own contract) and the grind
    /// continues on wave one. The shop is left closed and the run live on return.
    /// With <paramref name="buyOnlyPreferred"/>, no other card is bought on the way — the
    /// grind waits for the target's offer — because a staging built around one upgrade
    /// (the dash) must not carry another card's side effects (the grenade's automatic
    /// bursts) into the state the pin assumes (#357).</summary>
    public static void PurchaseUpgrade(DungeonSetup game, string name, bool buyOnlyPreferred = false,
        int maxFrames = 60000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
            {
                game.StartRun();
                continue;
            }
            if (game.UpgradeLevels.TryGetValue(name, out var level) && level >= 1)
            {
                if (game.Phase == DungeonPhase.UpgradeChoice)
                    game.CloseUpgradeMenu();
                return;
            }
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                if (buyOnlyPreferred ? !BuyPreferredOnly(game, name) : !BuyAnyAffordable(game, name))
                    game.CloseUpgradeMenu();
                continue;
            }
            game.Update(Dt, PlayOneFrame(game));
        }
    }

    /// <summary>Buys the named choice only, when the open shop offers it and the purse
    /// pays; false otherwise. The strict cousin of <see cref="BuyAnyAffordable"/>: a
    /// staging built around one upgrade must not side-buy the rest of the pool.</summary>
    public static bool BuyPreferredOnly(DungeonSetup game, string name)
    {
        for (var slot = 0; slot < game.PendingChoices.Count; slot++)
        {
            if (game.PendingChoices[slot].Name != name)
                continue;
            var before = game.Coins;
            game.ChooseUpgrade(slot);
            if (game.Coins < before)
                return true;
        }
        return false;
    }

    /// <summary>Buys an affordable choice in the open shop, preferring the named upgrade;
    /// false when none is affordable. A purchase counts only when the purse pays: a maxed
    /// card's next-level cost can read affordable, but the core refuses to sell past max —
    /// trying it falls through to the other slots instead of claiming a buy.</summary>
    public static bool BuyAnyAffordable(DungeonSetup game, string? prefer = null)
    {
        if (prefer is not null)
        {
            for (var slot = 0; slot < game.PendingChoices.Count; slot++)
            {
                if (game.PendingChoices[slot].Name != prefer)
                    continue;
                var before = game.Coins;
                game.ChooseUpgrade(slot);
                if (game.Coins < before)
                    return true;
            }
        }

        for (var slot = 0; slot < game.PendingChoices.Count; slot++)
        {
            var before = game.Coins;
            game.ChooseUpgrade(slot);
            if (game.Coins < before)
                return true;
        }
        return false;
    }

    /// <summary>Plays until the shop opens with nothing affordable left: every offered
    /// choice costs more than the purse. Run-overs restart the run (the grind outlives one
    /// life); false means the frames ran out first.</summary>
    public static bool BuyUntilBroke(DungeonSetup game, int maxFrames = 60000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
            {
                game.StartRun();
                continue;
            }
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                if (!BuyAnyAffordable(game))
                    return true;
                continue; // bought one; the shop stays open for more
            }
            game.Update(Dt, PlayOneFrame(game));
        }
        return false;
    }

    /// <summary>Plays until the named upgrade reaches its max level, buying it in every
    /// shop where it is offered and affordable. Run-overs restart the run (the offer
    /// lottery outlives one life — the reset also resets the target's level, so the grind
    /// re-buys it); false means the frames ran out first.</summary>
    public static bool BuyToMax(DungeonSetup game, string name, int maxFrames = 60000)
    {
        var spec = DungeonUpgrades.Pool.First(p => p.Spec.Name == name).Spec;
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (game.Phase == DungeonPhase.RunOver)
            {
                game.StartRun();
                continue;
            }
            if (game.UpgradeLevels.TryGetValue(name, out var level) && level >= spec.MaxLevel)
                return true;
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                if (!BuyAnyAffordable(game, name))
                    game.CloseUpgradeMenu();
                continue;
            }
            game.Update(Dt, PlayOneFrame(game));
        }
        return false;
    }

    /// <summary>Keeps shooting (kiting) until some chaser dies; returns how many died.</summary>
    public static int ShootKillNearest(DungeonSetup game, int maxFrames = 6000)
    {
        var before = game.Kills;
        for (var frame = 0; frame < maxFrames && game.Kills == before; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                return game.Kills - before;
            game.Update(Dt, PlayOneFrame(game));
        }
        return game.Kills - before;
    }

    /// <summary>Shoots until one bullet lands, then returns: pins the two-tap damage model.</summary>
    public static void ShootUntilHealthDrops(DungeonSetup game, int maxFrames = 3000)
    {
        var startHealth = TotalHealth(game);
        for (var frame = 0; frame < maxFrames && TotalHealth(game) == startHealth; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                return;
            game.Update(Dt, PlayOneFrame(game));
        }
    }

    /// <summary>
    /// Plays until a chaser dies to the dash, returning how many died. Buys dash first
    /// when the run has not yet unlocked it (#296); the stop condition is the kill count,
    /// not the field size — the field refills on its own respawn delay.
    /// </summary>
    public static int DashKillNearest(DungeonSetup game, int maxFrames = 20000)
    {
        if (!game.DashUnlocked)
            PurchaseUpgrade(game, DungeonUpgrades.Dash);
        var killsBefore = game.Kills;
        for (var frame = 0; frame < maxFrames && game.Kills == killsBefore; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                continue;
            game.Update(Dt, PlayOneFrame(game));
        }
        return game.Kills - killsBefore;
    }

    /// <summary>Walks the player into the nearest chaser until it lands one contact hit.</summary>
    public static DungeonFrame WalkIntoContactHit(DungeonSetup game, int maxFrames = 900)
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
    /// Plays the survivor bot until the predicate holds, buying an affordable choice when a
    /// wave rollover opens the shop and closing it unpaid when nothing is affordable;
    /// returns false when the run ended first. The long-horizon loop the wave pins need
    /// (a wave outlives any single kill).
    /// </summary>
    public static bool PlayUntil(DungeonSetup game, Func<DungeonSetup, bool> done, int maxFrames = 30000)
    {
        for (var frame = 0; frame < maxFrames; frame++)
        {
            if (done(game))
                return true;
            if (game.Phase == DungeonPhase.RunOver)
                return false;
            if (game.Phase == DungeonPhase.UpgradeChoice)
            {
                if (!BuyAnyAffordable(game))
                    game.CloseUpgradeMenu();
                continue;
            }
            game.Update(Dt, PlayOneFrame(game));
        }
        return done(game);
    }

    /// <summary>Idle frames: neutral input, so dashes burn out and freezes drain.</summary>
    public static void PlayIdle(DungeonSetup game, int frames)
    {
        for (var i = 0; i < frames; i++)
            game.Update(Dt, new DungeonInput(0f, 0f, Dash: false));
    }

    /// <summary>
    /// One frame of pure retreat: every close chaser contributes its own away-push,
    /// weighted by closeness — a ring around the player sums to a real escape, where the
    /// pack's center of mass would read a ring as "no threat this way" (the separated pack
    /// surrounds instead of trailing). Slides along walls; the cornered fallback runs along
    /// the wall with the more room, the only escape that does not walk back into the pack.
    /// </summary>
    public static DungeonInput FleeOneFrame(DungeonSetup game)
    {
        if (game.Enemies.Count == 0)
            return new DungeonInput(0f, 0f, Dash: false);

        var (rdx, rdy) = (0f, 0f);
        var (centerX, centerY) = (0f, 0f);
        foreach (var enemy in game.Enemies)
        {
            centerX += enemy.X;
            centerY += enemy.Y;
            var dx = game.PlayerX - enemy.X;
            var dy = game.PlayerY - enemy.Y;
            var d = MathF.Sqrt(dx * dx + dy * dy);
            if (d > 250f || d < 0.001f)
                continue;
            var weight = (250f - d) / 250f;
            rdx += dx / d * weight;
            rdy += dy / d * weight;
        }

        if (rdx * rdx + rdy * rdy <= 0.001f)
        {
            // Nothing close enough to push: fall back to the pack's center of mass.
            rdx = game.PlayerX - centerX / game.Enemies.Count;
            rdy = game.PlayerY - centerY / game.Enemies.Count;
        }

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

    private static float TotalHealth(DungeonSetup game)
    {
        var total = 0;
        foreach (var enemy in game.Enemies)
            total += enemy.Health;
        return total;
    }

    /// <summary>
    /// One frame of survivor play: aim at the nearest chaser and hold fire — the gun is the
    /// starting weapon and does the grinding from range (#296). While any chaser is close
    /// enough to land a hit, retreat from the pack's center of mass while shooting. When
    /// dash is owned and ready and the target is near, dash through it instead.
    /// </summary>
    private static DungeonInput PlayOneFrame(DungeonSetup game)
    {
        if (game.Enemies.Count == 0)
            return new DungeonInput(0f, 0f, Dash: false);

        DungeonEnemy target = game.Enemies[0];
        var best = float.MaxValue;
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
        }

        var tdx = target.X - game.PlayerX;
        var tdy = target.Y - game.PlayerY;
        var targetDist = MathF.Sqrt(tdx * tdx + tdy * tdy);
        var aim = targetDist > 0.001f ? (tdx / targetDist, tdy / targetDist) : (1f, 0f);

        if (game.DashUnlocked && game.DashReady && targetDist < 90f)
            return new DungeonInput(aim.Item1, aim.Item2, AimX: aim.Item1, AimY: aim.Item2, Shoot: true, Dash: true);

        // Always moving while shooting: standing still lets five chasers converge from all
        // sides at once. Kite backward out of mid range, close from far, hold only in the
        // comfortable band — the gun aims at the nearest regardless of the feet (#296).
        var (moveX, moveY) = (0f, 0f);
        if (targetDist < 250f)
        {
            var flee = FleeOneFrame(game);
            (moveX, moveY) = (flee.MoveX, flee.MoveY);
        }
        else if (targetDist > 400f)
        {
            (moveX, moveY) = aim;
        }

        // Safe moments vacuum coins: the purse is the between-wave shop's currency, and
        // the kills drop theirs behind the kiting. The wide margin keeps the detour from
        // walking into a closing pack.
        if (targetDist > 350f && game.CoinsOnGround.Count > 0)
        {
            DungeonCoin nearestCoin = game.CoinsOnGround[0];
            var bestCoin = float.MaxValue;
            foreach (var candidate in game.CoinsOnGround)
            {
                var cdx = candidate.X - game.PlayerX;
                var cdy = candidate.Y - game.PlayerY;
                var d = cdx * cdx + cdy * cdy;
                if (d >= bestCoin)
                    continue;
                bestCoin = d;
                nearestCoin = candidate;
            }
            var coinDist = MathF.Sqrt(bestCoin);
            if (coinDist > 0.001f)
                return new DungeonInput((nearestCoin.X - game.PlayerX) / coinDist,
                    (nearestCoin.Y - game.PlayerY) / coinDist,
                    AimX: aim.Item1, AimY: aim.Item2, Shoot: true, Dash: false);
        }

        return new DungeonInput(moveX, moveY, AimX: aim.Item1, AimY: aim.Item2, Shoot: true, Dash: false);
    }
}
