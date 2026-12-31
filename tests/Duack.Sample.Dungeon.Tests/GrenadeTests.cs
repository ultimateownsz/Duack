using System;
using System.Collections.Generic;
using System.Linq;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the grenade upgrade (#345): a one-level shop card whose buy arms an automatic,
/// cooldown-gated lob — the grenade throws itself on the authored cadence once the card
/// is owned (owning the card is the demand, the cooldown the only gate; no throw input
/// exists), flying the authored distance along the player's facing and killing every
/// chaser inside the blast radius of the arrival point at once.
/// </summary>
public class DungeonGrenadeTests
{
    private const float Dt = DungeonTestPlay.Dt;

    [Fact]
    public void A_bought_grenade_throws_a_gated_lob()
    {
        var game = DungeonTestPlay.NewGame();

        // No card, no throw: the cadence runs from the first frame, but nothing launches
        // before the purchase.
        DungeonTestPlay.PlayIdle(game, 30);
        Assert.Empty(game.GrenadesInFlight);
        Assert.Equal(0f, game.GrenadeCooldownRemaining, 0.001f);

        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The grenade throws itself the moment the card is owned: the first frame after
        // the purchase launches the lob — owning the card is the demand, so there is no
        // throw input to press (#345).
        game.Update(Dt, new DungeonInput());
        Assert.NotEmpty(game.GrenadesInFlight);
        Assert.True(game.GrenadeCooldownRemaining > 0f, "the throw must start the cooldown gate");

        // The lob rides its authored airtime: one frame before the nominal arrival it is
        // still airborne (a hit-stop pause can only delay the arrival, never shorten it).
        var flightFrames = (int)MathF.Ceiling(DungeonTuning.GrenadeFlightSeconds / Dt);
        for (var i = 1; i < flightFrames; i++)
            game.Update(Dt, new DungeonInput());
        Assert.NotEmpty(game.GrenadesInFlight);

        // The lane sits empty the moment the lob has arrived: the readback empties as
        // the burst resolves, never showing a dead lob through the kill freeze's
        // pause (the slack absorbs hit-stop pauses along the way).
        for (var i = 0; i < 15; i++)
            game.Update(Dt, new DungeonInput());
        Assert.Empty(game.GrenadesInFlight);

        // While the gate burns, no second lob: mid-gate and one frame before the nominal
        // elapse the lane is still empty and the gate still armed.
        for (var i = 0; i < 65; i++)
            game.Update(Dt, new DungeonInput());
        Assert.Empty(game.GrenadesInFlight);
        Assert.True(game.GrenadeCooldownRemaining > 0f, "the gate must still burn mid-cooldown");

        // The frame the gate elapses, the cadence throws again on its own and rearms
        // at the full authored value: the decrement and the relaunch share the frame,
        // so the readable signal is the lane refilling while the gate reads full.
        var guard = 0;
        while (game.GrenadesInFlight.Count == 0 && game.GrenadeCooldownRemaining > 0f && guard++ < 400)
            game.Update(Dt, new DungeonInput());
        Assert.True(guard <= 400, "the cooldown never elapsed");
        Assert.NotEmpty(game.GrenadesInFlight);
        Assert.Equal(DungeonTuning.GrenadeCooldownSeconds, game.GrenadeCooldownRemaining, 0.001f);
    }

    [Fact]
    public void The_flight_readback_names_the_arrival_point()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // Face +X and launch: the facing updates before the throw reads it, so the lob
        // flies down +X from wherever the player stands. Closing the shop leaves the last
        // kill's freeze armed, and the freeze holds the world a few frames before the
        // launch — the player's whole drift before the throw is the one simulated frame
        // that both moves and launches.
        var playerXBefore = game.PlayerX;
        var playerYBefore = game.PlayerY;
        var guard = 0;
        while (game.GrenadesInFlight.Count == 0 && guard++ < 30)
            game.Update(Dt, new DungeonInput(1f, 0f));
        Assert.True(guard <= 30, "the lob never launched after the purchase");

        // Every airborne frame reports the same arrival point — the constant the heads'
        // AoE ring hangs on (#354) — sitting the authored throw distance down the faced
        // direction, and the lob's last airborne position is that arrival: the ring
        // marks where the burst lands, never a moving target.
        var arrivals = new List<(float X, float Y)>();
        float lastX = 0f, lastY = 0f;
        guard = 0;
        while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
        {
            var grenade = game.GrenadesInFlight[0];
            arrivals.Add((grenade.ArrivalX, grenade.ArrivalY));
            lastX = grenade.X;
            lastY = grenade.Y;
            game.Update(Dt, new DungeonInput());
        }

        Assert.True(arrivals.Count > 0, "the lob must be airborne after the launch");
        Assert.All(arrivals, a =>
        {
            Assert.Equal(arrivals[0].X, a.X, 0.5f);
            Assert.Equal(arrivals[0].Y, a.Y, 0.5f);
        });

        var arrivalX = arrivals[0].X;
        var arrivalY = arrivals[0].Y;
        Assert.InRange(arrivalX - playerXBefore, DungeonTuning.GrenadeThrowDistance - 5f,
            DungeonTuning.GrenadeThrowDistance + 5f);
        Assert.InRange(Math.Abs(arrivalY - playerYBefore), 0f, 5f);

        var step = DungeonTuning.GrenadeThrowDistance / DungeonTuning.GrenadeFlightSeconds * Dt;
        var closingDistance = MathF.Sqrt((arrivalX - lastX) * (arrivalX - lastX)
            + (arrivalY - lastY) * (arrivalY - lastY));
        Assert.InRange(closingDistance, 0f, step + 0.5f);
    }

    [Fact]
    public void The_burst_kills_exactly_the_enemies_inside_the_blast_radius()
    {
        var burst = MeasureBurst(insiders => insiders is >= 5 and <= 8);

        // The staged pack rides the lob's flight into the disc: the kill count must be
        // exactly the chasers inside the blast radius at the arrival point — nobody
        // inside survives, nobody outside dies (#345).
        Assert.InRange(burst.Insiders, 5, 8);
        Assert.Equal(burst.Insiders, burst.Kills);
    }

    [Fact]
    public void The_burst_fires_the_shake_and_the_kill_particles()
    {
        var burst = MeasureBurst(insiders => insiders >= 1);

        // The burst rides the existing kill juice: every chaser the disc takes bursts
        // its particles and kicks the camera — the explosion is felt, not invented (#345).
        Assert.True(burst.Kills >= 1, "the staged burst must kill at least one chaser");
        Assert.True(burst.ParticlesAfter > burst.ParticlesBefore, "the burst must spawn kill particles");
        Assert.True(burst.ShakeAfter > 0f, "the burst must kick the camera");
    }

    [Fact]
    public void The_burst_pays_the_kill_freeze()
    {
        var burst = MeasureBurst(insiders => insiders >= 1);

        // The burst's kills pay the same hit-stop every other kill pays: the world holds
        // its pose through the authored freeze after the burst (#345).
        Assert.True(burst.Kills >= 1, "the staged burst must kill at least one chaser");
        Assert.True(burst.FreezeAtKill > 0f, "the burst must leave the kill freeze running");
    }

    [Fact]
    public void The_grenade_card_is_offered_and_buys_once()
    {
        // The pool offers the grenade to everyone — no prerequisite — and its single
        // level is the whole weapon: owning the card is the demand (#345).
        var entry = DungeonUpgrades.Pool.First(u => u.Spec.Name == DungeonUpgrades.Grenade);
        Assert.Null(entry.Requires);
        Assert.Equal(1, entry.Spec.MaxLevel);

        // The real flow buys it exactly once: the grind lands the card, and a maxed card
        // stops being offered — the draw excludes it afterwards.
        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);
        Assert.Equal(1, game.UpgradeLevels[DungeonUpgrades.Grenade]);
        Assert.DoesNotContain(DungeonUpgrades.Grenade,
            DungeonUpgrades.DrawChoices(game.UpgradeLevels, new Random(5)));
    }

    private sealed record BurstMeasurement(
        int Insiders,
        int Kills,
        int ParticlesBefore,
        int ParticlesAfter,
        float ShakeAfter,
        float FreezeAtKill);

    /// <summary>
    /// Rides the automatic cadence until a lob detonates on a decidable pack: waits for
    /// each launch, reads the pack's positions on the frame the detonation resolves
    /// against (the frame before the killing one), predicts the arrival point from the
    /// launch origin and the flight's own direction, and requires nobody standing on the
    /// blast boundary — a member there could flip either way on float dust, so the
    /// staged moment must keep the boundary clear. Accepts the first burst whose
    /// inside-count satisfies <paramref name="accept"/>; fails honestly, with every
    /// measurement seen, when no lob stages one.
    /// </summary>
    private static BurstMeasurement MeasureBurst(Func<int, bool> accept)
    {
        var seen = new List<string>();
        for (var seed = 1234; seed < 1242; seed++)
        {
            var game = DungeonTestPlay.NewGame(seed);
            game.AutoFire = false;
            DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

            // Face the pack's bulk: the lob flies at the converging column, so the disc
            // lands on its middle instead of on empty field.
            var (faceX, faceY) = PackDirection(game);
            game.Update(Dt, new DungeonInput(faceX, faceY));

            // Let the grind's leftovers drain (in-flight bullets, burn-out particles) so
            // a measured burst's accounting is clean: no stray kill, a zero baseline.
            var drain = 0;
            while ((game.Bullets.Count > 0 || game.Particles.Count > 0) && drain++ < 300)
            {
                if (game.Phase != DungeonPhase.Running)
                    break;
                game.Update(Dt, new DungeonInput());
            }

            for (var lob = 0; lob < 6; lob++)
            {
                var guard = 0;
                while (game.GrenadesInFlight.Count == 0)
                {
                    if (game.Phase != DungeonPhase.Running || guard++ > 400)
                        break;
                    game.Update(Dt, new DungeonInput());
                }
                if (game.GrenadesInFlight.Count == 0 || game.Phase != DungeonPhase.Running)
                {
                    seen.Add($"seed {seed} lob {lob}: no launch (phase={game.Phase})");
                    break;
                }

                var cleanField = game.Bullets.Count == 0;
                var originX = game.PlayerX;
                var originY = game.PlayerY;
                var killsBefore = game.Kills;
                var particlesBefore = game.Particles.Count;

                float prevGx = 0f, prevGy = 0f, dirX = 1f, dirY = 0f;
                var havePrevGrenade = false;
                var haveDir = false;
                float? freezeAtKill = null;
                var packBefore = new List<(float X, float Y)>();
                var packAtKillTime = new List<(float X, float Y)>();
                guard = 0;
                while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
                {
                    var g = game.GrenadesInFlight[0];
                    if (havePrevGrenade && !haveDir)
                    {
                        var ddx = g.X - prevGx;
                        var ddy = g.Y - prevGy;
                        var len = MathF.Sqrt(ddx * ddx + ddy * ddy);
                        if (len > 0.001f)
                        {
                            dirX = ddx / len;
                            dirY = ddy / len;
                            haveDir = true;
                        }
                    }
                    prevGx = g.X;
                    prevGy = g.Y;
                    havePrevGrenade = true;
                    packAtKillTime = packBefore;
                    packBefore = game.Enemies.Select(e => (e.X, e.Y)).ToList();
                    game.Update(Dt, new DungeonInput());
                    // The kill frame's own readback: the freeze is armed during the
                    // burst and only decays from the next frame on, so this is the one
                    // place it is still readable at full value.
                    if (game.Kills > killsBefore && freezeAtKill is null)
                        freezeAtKill = game.FreezeRemaining;
                }

                if (game.GrenadesInFlight.Count > 0 || game.Phase != DungeonPhase.Running)
                {
                    seen.Add($"seed {seed} lob {lob}: the flight never resolved (phase={game.Phase})");
                    break;
                }
                if (!cleanField)
                {
                    seen.Add($"seed {seed} lob {lob}: skipped, bullets airborne");
                    continue;
                }
                if (!haveDir || packAtKillTime.Count == 0)
                {
                    seen.Add($"seed {seed} lob {lob}: the flight gave no readable line");
                    break;
                }

                var detX = originX + DungeonTuning.GrenadeThrowDistance * dirX;
                var detY = originY + DungeonTuning.GrenadeThrowDistance * dirY;
                var distances = packAtKillTime
                    .Select(p => MathF.Sqrt((p.X - detX) * (p.X - detX) + (p.Y - detY) * (p.Y - detY)))
                    .OrderBy(d => d)
                    .ToList();
                var insiders = distances.Count(d => d <= DungeonTuning.GrenadeBlastRadius);
                var banded = distances.Count(d =>
                    d > DungeonTuning.GrenadeBlastRadius - 2f && d < DungeonTuning.GrenadeBlastRadius + 2f);
                var kills = game.Kills - killsBefore;
                seen.Add($"seed {seed} lob {lob}: insiders={insiders} kills={kills} banded={banded}");
                if (banded > 0 || !accept(insiders))
                    continue;

                return new BurstMeasurement(insiders, kills, particlesBefore, game.Particles.Count,
                    game.ShakeMagnitude, freezeAtKill ?? 0f);
            }
        }

        Assert.Fail("no lob staged a decidable pack — the staging or the cadence drifted: "
                    + string.Join("; ", seen));
        return null!;
    }

    /// <summary>The unit direction from the player toward the pack's center of mass.</summary>
    private static (float X, float Y) PackDirection(DungeonSetup game)
    {
        float sumX = 0f, sumY = 0f;
        foreach (var enemy in game.Enemies)
        {
            sumX += enemy.X - game.PlayerX;
            sumY += enemy.Y - game.PlayerY;
        }

        var length = MathF.Sqrt(sumX * sumX + sumY * sumY);
        return length > 0.001f ? (sumX / length, sumY / length) : (1f, 0f);
    }
}
