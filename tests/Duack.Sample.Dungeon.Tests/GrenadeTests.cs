using System;
using System.Collections.Generic;
using System.Linq;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the grenade upgrade (#345): a one-level shop card whose buy arms an automatic,
/// cooldown-gated lob — the grenade throws itself on the authored cadence once the card
/// is owned (owning the card is the demand, the cooldown the only gate; no throw input
/// exists), flying at the chaser nearest the player at throw time — the facing only as
/// the empty-field fallback, the arrival clamped inside the map (#357) — and killing
/// every chaser inside the blast radius of the arrival point at once.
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

        // The lob rides its authored airtime: one live tick before the nominal arrival it
        // is still airborne. The launch update itself was the flight's first tick; kills
        // may pause the world (hit-stop) and a burst that downs the wave's quota opens
        // the shop — neither shortens the flight, so the pin counts live ticks and
        // closes any shop on the way, keeping the cadence asserts on a live world.
        var flightFrames = (int)MathF.Ceiling(DungeonTuning.GrenadeFlightSeconds / Dt);
        var ticks = 1;
        var guard = 0;
        while (ticks < flightFrames - 1 && guard++ < 400)
        {
            if (game.Phase == DungeonPhase.UpgradeChoice)
                game.CloseUpgradeMenu();
            if (game.Phase == DungeonPhase.Running && game.FreezeRemaining <= 0f)
                ticks++;
            game.Update(Dt, new DungeonInput());
        }
        Assert.True(guard <= 400, "the flight never reached its second-to-last tick");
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
        var guard2 = 0;
        while (game.GrenadesInFlight.Count == 0 && game.GrenadeCooldownRemaining > 0f && guard2++ < 400)
        {
            if (game.Phase == DungeonPhase.UpgradeChoice)
                game.CloseUpgradeMenu();
            game.Update(Dt, new DungeonInput());
        }
        Assert.True(guard2 <= 400, "the cooldown never elapsed");
        Assert.NotEmpty(game.GrenadesInFlight);
        Assert.Equal(DungeonTuning.GrenadeCooldownSeconds, game.GrenadeCooldownRemaining, 0.001f);
    }

    [Fact]
    public void The_flight_readback_names_the_arrival_point()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // A staged pack gives the throw an unambiguous target (#357): the nearest chaser
        // behind the facing. The staged scenario launches on the first live frame — no
        // freeze left armed, no stray shots in the air.
        game.StageScenario(640f, 360f, 1f, 0f,
            new DungeonEnemy[] { new(500f, 360f, 2), new(900f, 200f, 2) });
        game.Update(Dt, new DungeonInput());

        // Every airborne frame reports the same arrival point — the constant the heads'
        // AoE ring hangs on (#354) — and the lob's last airborne position is that
        // arrival: the ring marks where the burst lands, never a moving target.
        var arrivals = new List<(float X, float Y, float Radius)>();
        var fractions = new List<float>();
        float lastX = 0f, lastY = 0f;
        var guard = 0;
        while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
        {
            var grenade = game.GrenadesInFlight[0];
            arrivals.Add((grenade.ArrivalX, grenade.ArrivalY, grenade.BlastRadius));
            fractions.Add(grenade.RemainingFraction);
            lastX = grenade.X;
            lastY = grenade.Y;
            game.Update(Dt, new DungeonInput());
        }

        Assert.True(arrivals.Count > 0, "the lob must be airborne after the launch");
        Assert.All(arrivals, a =>
        {
            Assert.Equal(arrivals[0].X, a.X, 0.5f);
            Assert.Equal(arrivals[0].Y, a.Y, 0.5f);
            Assert.Equal(arrivals[0].Radius, a.Radius);
        });

        // The readback also carries the flight's remaining fraction (#358): it rides the
        // authored airtime from the launch toward 0 at the arrival — strictly decreasing,
        // no wall clock — the deterministic phase the heads' approach flash pulses on.
        Assert.True(fractions[0] > 0.9f,
            $"the fraction must start at the launch, was {fractions[0]}");
        Assert.True(fractions[^1] < 0.1f,
            $"the fraction must end at the arrival, was {fractions[^1]}");
        for (var i = 1; i < fractions.Count; i++)
            Assert.True(fractions[i] < fractions[i - 1],
                $"the remaining fraction must strictly decrease through the flight, {fractions[i - 1]} then {fractions[i]}");

        // The readback also carries the flight's blast radius (#361): the
        // owner's level's authored value, committed at throw - the constant the
        // heads' ring hangs on now, never driftable from the burst the sim
        // resolves. A level-1 owner's flight carries the level-1 radius.
        Assert.Equal(DungeonTuning.GrenadeBlastRadius(1), arrivals[0].Radius);

        var arrivalX = arrivals[0].X;
        var arrivalY = arrivals[0].Y;
        var distance = MathF.Sqrt((640f - arrivalX) * (640f - arrivalX)
            + (360f - arrivalY) * (360f - arrivalY));
        var step = distance / DungeonTuning.GrenadeFlightSeconds * Dt;
        var closingDistance = MathF.Sqrt((arrivalX - lastX) * (arrivalX - lastX)
            + (arrivalY - lastY) * (arrivalY - lastY));
        Assert.InRange(closingDistance, 0f, step + 0.5f);
    }

    [Fact]
    public void The_lob_flies_to_the_enemy_nearest_the_player()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The kiting problem staged still (#357): the nearest chaser stands BEHIND the
        // player — the pack a kiting loop runs from — while the facing points ahead. The
        // lob must fly at the chaser's throw-time position, not along the facing.
        game.StageScenario(640f, 360f, 1f, 0f,
            new DungeonEnemy[] { new(500f, 360f, 2), new(900f, 200f, 2) });

        game.Update(Dt, new DungeonInput());
        Assert.NotEmpty(game.GrenadesInFlight);

        // The arrival point sits on the targeted chaser's throw-time position, within the
        // flight's own tolerance: the ring (and the burst) land where the enemy stood when
        // the throw left, never where the walk direction pointed.
        var flight = game.GrenadesInFlight[0];
        var dx = flight.ArrivalX - 500f;
        var dy = flight.ArrivalY - 360f;
        Assert.True(MathF.Sqrt(dx * dx + dy * dy) <= 2f,
            $"the lob must arrive on the targeted enemy's throw-time position, " +
            $"was ({flight.ArrivalX}, {flight.ArrivalY})");
    }

    [Fact]
    public void An_empty_field_falls_back_to_the_facing_and_clamps_the_arrival_inside_the_map()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The field is empty (the burst-and-respawn cadence leaves it so between throws):
        // the fallback throws along the last facing — here straight at the top edge, where
        // the authored reach overshoots the map (#357).
        game.StageScenario(640f, 12f, 0f, -1f, Array.Empty<DungeonEnemy>());

        game.Update(Dt, new DungeonInput());
        var flight = game.GrenadesInFlight[0];

        // The fallback still faces — the arrival rides the faced direction (straight up,
        // no sideways drift) — and the clamp holds it inside the map: the arrival sits on
        // the bound itself, never past it.
        Assert.InRange(flight.ArrivalX, 638f, 642f);
        Assert.InRange(flight.ArrivalY, 0f, DungeonTuning.WorldHeight);
        Assert.True(flight.ArrivalY <= 2f,
            $"the fallback's arrival must clamp inside the map, was {flight.ArrivalY}");
    }

    [Fact]
    public void The_burst_catches_the_pack_trailing_a_kiting_runner()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The kiting loop staged (#357): the runner holds the run direction while the pack
        // trails behind — the chasers cluster a couple hundred units back, nothing stands
        // ahead. The facing-direction lob flew ahead and landed on empty ground.
        var pack = new DungeonEnemy[6];
        for (var i = 0; i < pack.Length; i++)
            pack[i] = new DungeonEnemy(660f + 12f * (i % 3), 330f + 20f * (i / 3), 2);
        game.StageScenario(900f, 360f, 1f, 0f, pack);

        // The runner keeps walking away while the lob flies back into the trailing pack.
        var killsBefore = game.Kills;
        var guard = 0;
        while (game.GrenadesInFlight.Count == 0 && guard++ < 30)
            game.Update(Dt, new DungeonInput(1f, 0f));
        Assert.True(guard <= 30, "the lob never launched");
        while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
            game.Update(Dt, new DungeonInput(1f, 0f));

        // The whole staged pack dies to the one burst — the pack a kiting runner leaves
        // behind is the lob's target, not empty ground.
        Assert.Equal(pack.Length, game.Kills - killsBefore);
        Assert.Empty(game.Enemies);
    }

    [Fact]
    public void A_throw_facing_the_map_edge_lands_inside_the_map()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The playtest's repro staged (#357): the runner parks against the right wall, the
        // facing points through it, the field is empty — the fallback lob must never
        // detonate off-map (the fixed-distance throw landed 160 units past the edge).
        game.StageScenario(DungeonTuning.WorldWidth - DungeonTuning.PlayerHalf, 360f, 1f, 0f,
            Array.Empty<DungeonEnemy>());

        game.Update(Dt, new DungeonInput());
        var flight = game.GrenadesInFlight[0];

        // The arrival lands inside the bounds, clamped onto the edge itself.
        Assert.InRange(flight.ArrivalX, 0f, DungeonTuning.WorldWidth);
        Assert.InRange(flight.ArrivalY, 0f, DungeonTuning.WorldHeight);
        Assert.True(flight.ArrivalX >= DungeonTuning.WorldWidth - 2f,
            $"the arrival must clamp onto the map's edge, was {flight.ArrivalX}");
    }

    [Fact]
    public void A_level_1_burst_kills_only_inside_its_smaller_radius()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The staged pack sits across the blast radii at KILL time (the chasers
        // close ~30 units during the flight): 30 from the arrival - inside the
        // level-1 blast - then 75, then 108 - outside the level-1 radius. The
        // level-1 burst must take the nearest ONLY (#361): the pack the player
        // bought at level 1 is the small blast, not the old one-size 110.
        var staged = new DungeonEnemy[]
        {
            new(600f, 360f, 2), new(705f, 360f, 2), new(738f, 360f, 2),
        };
        var (killsBefore, _) = BurstTheStagedPack(game, staged, grenadeLevel: 1, out var guardOk);
        Assert.True(guardOk, "the staged lob never resolved");

        Assert.Equal(1, killsBefore);
        Assert.Equal(2, game.Enemies.Count);
    }

    [Fact]
    public void A_higher_level_widens_the_burst_to_that_level_s_radius()
    {
        var game = DungeonTestPlay.NewGame();
        game.AutoFire = false;
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);

        // The same staged pack, re-staged per owner level: the level-2 (85)
        // burst takes the second chaser (kill-time 75) too, the level-3 (110)
        // burst takes the third (kill-time 108) - the widening is the owner's
        // level's authored radius, nothing else (#361).
        var staged = new DungeonEnemy[]
        {
            new(600f, 360f, 2), new(705f, 360f, 2), new(738f, 360f, 2),
        };
        var expected = new[] { 1, 2, 3 };
        for (var level = 1; level <= expected.Length; level++)
        {
            var (killsDelta, blastRadius) = BurstTheStagedPack(game, staged, grenadeLevel: level, out var guardOk);
            Assert.True(guardOk, "the staged lob never resolved");

            Assert.Equal(expected[level - 1], killsDelta);
            // The flight's readback names this level's radius too: the value
            // the heads' ring draws is the burst the sim resolves (#361).
            Assert.Equal(DungeonTuning.GrenadeBlastRadius(level), blastRadius);
        }

        Assert.Equal(0, game.Enemies.Count);
    }

    /// <summary>
    /// Stages the pack at the owner's given grenade level, rides the automatic
    /// cadence to the launch and the burst, and returns the burst's kill delta
    /// plus the flight's committed blast radius, read off the airborne readback;
    /// <paramref name="guardOk"/> is false when the lob never resolved.
    /// </summary>
    private static (int Kills, float BlastRadius) BurstTheStagedPack(DungeonSetup game, DungeonEnemy[] staged,
        int grenadeLevel, out bool guardOk)
    {
        game.StageScenario(640f, 360f, 1f, 0f, staged, grenadeLevel);
        var killsBefore = game.Kills;
        var guard = 0;
        while (game.GrenadesInFlight.Count == 0 && guard++ < 30)
            game.Update(Dt, new DungeonInput());
        var blastRadius = game.GrenadesInFlight.Count > 0 ? game.GrenadesInFlight[0].BlastRadius : 0f;
        while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
            game.Update(Dt, new DungeonInput());
        guardOk = guard <= 120;
        return (game.Kills - killsBefore, blastRadius);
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
    public void The_grenade_card_reoffers_until_max()
    {
        // The pool offers the grenade to everyone — no prerequisite — and the card
        // grows through three levels (#361): the shop re-offers it while below max
        // (the widening path), and a maxed card stops being offered.
        var entry = DungeonUpgrades.Pool.First(u => u.Spec.Name == DungeonUpgrades.Grenade);
        Assert.Null(entry.Requires);
        Assert.Equal(3, entry.Spec.MaxLevel);

        var game = DungeonTestPlay.NewGame();
        DungeonTestPlay.PurchaseUpgrade(game, DungeonUpgrades.Grenade);
        Assert.Equal(1, game.UpgradeLevels[DungeonUpgrades.Grenade]);

        // Below max the grenade is ELIGIBLE - it can appear in the random draw
        // (the re-offer is the widening path); a maxed card can never. Pinned as
        // a seed sweep: the draw is random, so per-seed appearance varies, but
        // some seed's draw must carry it below max and no seed's may at max.
        var offeredBelowMax = 0;
        var offeredAtMax = 0;
        for (var seed = 0; seed < 24; seed++)
        {
            var belowMax = new Dictionary<string, int> { [DungeonUpgrades.Grenade] = 1 };
            if (DungeonUpgrades.DrawChoices(belowMax, new Random(seed)).Contains(DungeonUpgrades.Grenade))
                offeredBelowMax++;
            var maxed = new Dictionary<string, int> { [DungeonUpgrades.Grenade] = DungeonTuning.GrenadeMaxLevel };
            if (DungeonUpgrades.DrawChoices(maxed, new Random(seed)).Contains(DungeonUpgrades.Grenade))
                offeredAtMax++;
        }

        Assert.True(offeredBelowMax > 0,
            "the grenade must be eligible below max - the re-offer is the widening path");
        Assert.True(offeredAtMax == 0, $"a maxed grenade card must never be offered ({offeredAtMax} draws carried it)");

        // The real flow buys it to max through the re-offers: the grind lands
        // levels 2 and 3, and the maxed card's draw excludes it afterwards.
        DungeonTestPlay.BuyToMax(game, DungeonUpgrades.Grenade);
        Assert.Equal(3, game.UpgradeLevels[DungeonUpgrades.Grenade]);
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
    /// against (the frame before the killing one), and takes the arrival point from the
    /// flight's own committed readback (#354) — with the targeted throw (#357) that point
    /// is the burst's real center, no extrapolation needed — and requires nobody standing
    /// on the blast boundary — a member there could flip either way on float dust, so the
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
                var killsBefore = game.Kills;
                var particlesBefore = game.Particles.Count;

                float? arrivalX = null, arrivalY = null;
                float? freezeAtKill = null;
                var packBefore = new List<(float X, float Y)>();
                var packAtKillTime = new List<(float X, float Y)>();
                guard = 0;
                while (game.GrenadesInFlight.Count > 0 && guard++ < 120)
                {
                    var g = game.GrenadesInFlight[0];
                    arrivalX ??= g.ArrivalX;
                    arrivalY ??= g.ArrivalY;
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
                if (arrivalX is null || arrivalY is null || packAtKillTime.Count == 0)
                {
                    seen.Add($"seed {seed} lob {lob}: the flight gave no readable line");
                    break;
                }

                var detX = arrivalX.Value;
                var detY = arrivalY.Value;
                var blast = DungeonTuning.GrenadeBlastRadius(game.UpgradeLevels[DungeonUpgrades.Grenade]);
                var distances = packAtKillTime
                    .Select(p => MathF.Sqrt((p.X - detX) * (p.X - detX) + (p.Y - detY) * (p.Y - detY)))
                    .OrderBy(d => d)
                    .ToList();
                var insiders = distances.Count(d => d <= blast);
                var banded = distances.Count(d =>
                    d > blast - 2f && d < blast + 2f);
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
}
