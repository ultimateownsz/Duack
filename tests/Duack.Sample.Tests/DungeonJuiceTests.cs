using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the juice layer: the hit-stop freeze on kills, the squash &amp; stretch poses on
/// dash start/stop and hits easing back to rest, and the particle trail and bursts (#286).
/// </summary>
public class DungeonJuiceTests
{
    private static DungeonController NewGame() => new(new Random(1234));

    private static void Idle(DungeonController game, int frames)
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
        Assert.Equal(DungeonTuning.HitStopSeconds, game.FreezeRemaining, 3f);

        // While frozen, nothing moves no matter what the player holds.
        var held = new DungeonInput(1f, 1f, Dash: true);
        var (px, py) = (game.PlayerX, game.PlayerY);
        var enemyBefore = (game.Enemies[0].X, game.Enemies[0].Y);
        game.Update(DungeonTestPlay.Dt, held);
        game.Update(DungeonTestPlay.Dt, held);
        Assert.Equal(px, game.PlayerX);
        Assert.Equal(py, game.PlayerY);
        Assert.Equal(enemyBefore, (game.Enemies[0].X, game.Enemies[0].Y));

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
        var game = NewGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // Stretch along X, squashed across it: the authored dash pose.
        Assert.Equal(1f + DungeonTuning.DashStretchPeak, game.PlayerScaleX, 3f);
        Assert.Equal(1f - DungeonTuning.DashCrossSquash, game.PlayerScaleY, 3f);
    }

    [Fact]
    public void Dash_up_stretches_along_y_instead()
    {
        var game = NewGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(0f, -1f, Dash: true));

        Assert.Equal(1f + DungeonTuning.DashStretchPeak, game.PlayerScaleY, 3f);
        Assert.Equal(1f - DungeonTuning.DashCrossSquash, game.PlayerScaleX, 3f);
    }

    [Fact]
    public void The_pose_eases_back_to_rest()
    {
        var game = NewGame();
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
        var game = NewGame();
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
        var game = NewGame();
        game.Update(DungeonTestPlay.Dt, new DungeonInput(1f, 0f, Dash: true));

        // Riding the burst, the trail keeps emitting short-lived particles.
        var trail = new DungeonInput(1f, 0f, Dash: true);
        for (var i = 0; i < 5; i++)
            game.Update(DungeonTestPlay.Dt, trail);
        Assert.True(game.Particles.Count > 0, "dashing must leave a particle trail");
        foreach (var particle in game.Particles)
        {
            Assert.InRange(particle.Life01, 0f, 1f);
            Assert.Equal(DungeonTuning.TrailParticleSize, particle.Size, 2f);
        }

        // Every trail particle is gone shortly after the burst ends.
        Idle(game, 30); // 0.5s
        Assert.Equal(0, game.Particles.Count);
    }

    [Fact]
    public void A_kill_bursts_particles_at_the_kill_site()
    {
        var game = NewGame();

        // Play the kill inline so the kill site is the chased enemy's position the frame
        // before it died (the chaser walks up to a frame between capture and death).
        var killsBefore = game.Kills;
        var (killX, killY) = (0f, 0f);
        for (var frame = 0; frame < 900 && game.Kills == killsBefore; frame++)
        {
            DungeonEnemy target = game.Enemies[0];
            var best = float.MaxValue;
            foreach (var candidate in game.Enemies)
            {
                var ddx = candidate.X - game.PlayerX;
                var ddy = candidate.Y - game.PlayerY;
                var d = ddx * ddx + ddy * ddy;
                if (d < best)
                {
                    best = d;
                    target = candidate;
                }
            }
            var dx = target.X - game.PlayerX;
            var dy = target.Y - game.PlayerY;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            if (dist < 0.001f)
                continue;
            (killX, killY) = (target.X, target.Y);
            var dash = dist < 60f && !game.PlayerDashing && !game.PlayerInvulnerable;
            game.Update(DungeonTestPlay.Dt, new DungeonInput(dx / dist, dy / dist, dash));
        }
        Assert.True(game.Kills > killsBefore, "the play loop must land a kill");

        Assert.True(game.Particles.Count >= DungeonTuning.KillBurstCount, "a kill must burst particles");
        foreach (var particle in game.Particles)
        {
            Assert.InRange(particle.X, killX - 40f, killX + 40f);
            Assert.InRange(particle.Y, killY - 40f, killY + 40f);
        }

        // The burst burns out within the authored particle lifetime (plus the freeze).
        Idle(game, (int)MathF.Ceiling((DungeonTuning.HitStopSeconds + DungeonTuning.KillParticleLifeSeconds) / DungeonTestPlay.Dt) + 2);
        Assert.Equal(0, game.Particles.Count);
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
