using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the juice layer: the hit-stop freeze on kills, the squash &amp; stretch poses on
/// dash start/stop and hits easing back to rest, and the particle trail and bursts (#286).
/// </summary>
public class DungeonJuiceTests
{
    private static DungeonSetup NewGame() => new(new Random(1234));

    private static void Idle(DungeonSetup game, int frames)
    {
        for (var i = 0; i < frames; i++)
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, Dash: false));
    }

    [Fact]
    public void A_kill_freezes_the_world_for_the_authored_hit_stop()
    {
        var game = NewGame();
        DungeonTestPlay.DashKillNearest(game);

        // The kill landed inside the play helper's last frame: the freeze is running.
        // Auto-fire goes off now: a second kill's freeze (or a shop pause) would ride on
        // this pin's tail.
        game.AutoFire = false;
        Assert.Equal(DungeonTuning.HitStopSeconds, game.FreezeRemaining, 3f);

        // While frozen, nothing moves no matter what the player holds. (The gun may have
        // emptied the field by the time the dash landed; the pin guards for that.)
        var held = new DungeonInput(1f, 1f, Dash: true);
        var (px, py) = (game.PlayerX, game.PlayerY);
        var enemiesBefore = game.Enemies.Select(e => (e.X, e.Y)).ToList();
        game.Update(DungeonTestPlay.Dt, held);
        game.Update(DungeonTestPlay.Dt, held);
        Assert.Equal(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
        var enemiesAfter = game.Enemies.Select(e => (e.X, e.Y)).ToList();
        Assert.Equal(enemiesBefore, enemiesAfter);

        // Past the freeze, the world runs again.
        for (var i = 0; i < (int)MathF.Ceiling(DungeonTuning.HitStopSeconds / DungeonTestPlay.Dt) + 2; i++)
            game.Update(DungeonTestPlay.Dt, held);
        Assert.Equal(0f, game.FreezeRemaining, 4f);
        var moved = MathF.Abs(game.PlayerX - px) + MathF.Abs(game.PlayerY - py);
        Assert.True(moved > 1f, "the world must resume after the hit-stop");
    }

    [Fact]
    public void Dash_start_stretches_along_the_dash_axis()
    {
        var game = DungeonTestPlay.NewDashingGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // Stretch along X, squashed across it: the authored dash pose.
        Assert.Equal(1f + DungeonTuning.DashStretchPeak, game.PlayerScaleX, 3f);
        Assert.Equal(1f - DungeonTuning.DashCrossSquash, game.PlayerScaleY, 3f);
    }

    [Fact]
    public void Dash_up_stretches_along_y_instead()
    {
        var game = DungeonTestPlay.NewDashingGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, -1f, Dash: true));

        Assert.Equal(1f + DungeonTuning.DashStretchPeak, game.PlayerScaleY, 3f);
        Assert.Equal(1f - DungeonTuning.DashCrossSquash, game.PlayerScaleX, 3f);
    }

    [Fact]
    public void The_pose_eases_back_to_rest()
    {
        var game = DungeonTestPlay.NewDashingGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // The deviation bleeds off exponentially (the dash-stop squash overwrites the
        // stretch mid-idle, so track the absolute deviation): well under a third of the
        // authored peak after 0.3s, fully back to scale 1 shortly after.
        Idle(game, 18); // 0.3s
        Assert.InRange(MathF.Abs(game.PlayerScaleX - 1f), 0f, DungeonTuning.DashStopSquash * 0.3f);
        Idle(game, 60); // 1.3s total
        Assert.Equal(1f, game.PlayerScaleX, 4f);
        Assert.Equal(1f, game.PlayerScaleY, 4f);
    }

    [Fact]
    public void Dash_stop_squashes_the_player()
    {
        var game = DungeonTestPlay.NewDashingGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // Ride out the burst; the end frame lands the dash-stop squash along the dash axis.
        Idle(game, 12);
        Assert.False(game.PlayerDashing);
        Assert.Equal(1f - DungeonTuning.DashStopSquash, game.PlayerScaleX, 3f);
        Assert.Equal(1f + DungeonTuning.DashStopStretch, game.PlayerScaleY, 3f);
    }

    [Fact]
    public void A_player_hit_squashes_the_player()
    {
        var game = NewGame();
        DungeonTestPlay.WalkIntoContactHit(game);

        Assert.Equal(1f - DungeonTuning.HitSquashPeak, game.PlayerScaleX, 3f);
        Assert.Equal(1f - DungeonTuning.HitSquashPeak, game.PlayerScaleY, 3f);
    }

    [Fact]
    public void Dash_leaves_a_trail_of_particles()
    {
        var game = DungeonTestPlay.NewDashingGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // Riding the burst, the trail keeps emitting short-lived particles. The dash can
        // contact-kill on the way — the kill burst rides along — so the pins read only the
        // trail-sized particles.
        var trail = new DungeonInput(1f, 0f, Dash: true);
        for (var i = 0; i < 5; i++)
            game.Update(DungeonTestPlay.Dt, trail);
        var trailParticles = game.Particles
            .Where(p => MathF.Abs(p.Size - DungeonTuning.TrailParticleSize) < 0.5f)
            .ToList();
        Assert.True(trailParticles.Count > 0, "dashing must leave a particle trail");
        foreach (var particle in trailParticles)
            Assert.InRange(particle.Life01, 0f, 1f);

        // Every trail particle is gone shortly after the burst ends.
        Idle(game, 30); // 0.5s
        Assert.DoesNotContain(game.Particles, p => MathF.Abs(p.Size - DungeonTuning.TrailParticleSize) < 0.5f);
    }

    [Fact]
    public void A_kill_bursts_particles_at_the_kill_site()
    {
        var game = NewGame();

        // Play the kill with the gun, tracking ONE target (re-identified each frame as the
        // chaser nearest its last known spot) so the kill site is where that chaser stood
        // when the killing bullet connected. Auto-fire off: a second kill's burst would ride
        // into this pin's site and burn-out asserts.
        game.AutoFire = false;
        var killsBefore = game.Kills;
        DungeonEnemy target = game.Enemies[0];
        var (killX, killY) = (target.X, target.Y);
        for (var frame = 0; frame < 3000 && game.Kills == killsBefore; frame++)
        {
            if (game.Phase != DungeonPhase.Running)
                break;

            // Re-identify the tracked chaser; the tracked one dying is the loop's exit.
            DungeonEnemy tracked = game.Enemies[0];
            var best = float.MaxValue;
            foreach (var candidate in game.Enemies)
            {
                var ddx = candidate.X - killX;
                var ddy = candidate.Y - killY;
                var d = ddx * ddx + ddy * ddy;
                if (d < best)
                {
                    best = d;
                    tracked = candidate;
                }
            }
            (killX, killY) = (tracked.X, tracked.Y);

            var dx = tracked.X - game.PlayerX;
            var dy = tracked.Y - game.PlayerY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001f)
                continue;
            game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, 0f, AimX: dx / dist, AimY: dy / dist, Shoot: true));
        }
        Assert.True(game.Kills > killsBefore, "the play loop must land a kill");

        // The kill burst reads the burst-sized particles only: the volley's muzzle sparks
        // (smaller, at the player's gun) are in flight too, and with a dense pack the
        // aimed line can cross another chaser — the cluster is the pin's site.
        var burst = game.Particles
            .Where(p => MathF.Abs(p.Size - DungeonTuning.KillParticleSize) < 0.5f)
            .ToList();
        Assert.True(burst.Count >= DungeonTuning.KillBurstCount, "a kill must burst particles");
        var centroidX = burst.Average(p => p.X);
        var centroidY = burst.Average(p => p.Y);
        foreach (var particle in burst)
        {
            Assert.InRange(particle.X, centroidX - 40f, centroidX + 40f);
            Assert.InRange(particle.Y, centroidY - 40f, centroidY + 40f);
        }

        // The burst burns out within the authored particle lifetime (plus the freeze).
        Idle(game, (int)MathF.Ceiling((DungeonTuning.HitStopSeconds + DungeonTuning.KillParticleLifeSeconds) / DungeonTestPlay.Dt) + 2);
        Assert.Empty(game.Particles);
    }

    [Fact]
    public void A_player_hit_bursts_particles_at_the_player()
    {
        var game = NewGame();
        DungeonTestPlay.WalkIntoContactHit(game);

        Assert.True(game.Particles.Count >= DungeonTuning.PlayerHitBurstCount, "a player hit must burst particles");
        foreach (var particle in game.Particles)
        {
            Assert.InRange(particle.Life01, 0f, 1f);
        }
    }
}
