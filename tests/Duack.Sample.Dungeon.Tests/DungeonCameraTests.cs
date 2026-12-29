using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Dungeon.Tests;

/// <summary>
/// Pins the camera rig: lookahead in the movement direction, exponential-lerp follow (never a
/// snap), world clamping, and screen shake with the authored exponential decay (#286).
/// </summary>
public class DungeonCameraTests
{
    private const float Dt = 1f / 60f;

    private static DungeonCamera NewCamera() =>
        new(new Random(7), DungeonTuning.WorldWidth / 2f, DungeonTuning.WorldHeight / 2f);

    [Fact]
    public void Follow_is_an_exponential_lerp_not_a_snap()
    {
        var camera = NewCamera();
        // A player standing 200 units away: one frame closes only the authored fraction of
        // the gap, exactly the exponential-lerp share.
        var targetX = camera.X + 200f;
        camera.Update(Dt, targetX, camera.Y, 0f, 0f);

        var expected = DungeonTuning.WorldWidth / 2f + 200f * (1f - MathF.Exp(-DungeonTuning.CameraFollowRate * Dt));
        Assert.Equal(expected, camera.X, 0.01f);
        Assert.True(targetX - camera.X > 1f, "the camera must not snap to the target");
    }

    [Fact]
    public void Follow_settles_on_the_player_plus_lookahead()
    {
        var camera = NewCamera();

        // Sustained movement to the right: the view settles one lookahead ahead of the player.
        for (var i = 0; i < 300; i++)
            camera.Update(Dt, 640f, 360f, 1f, 0f);
        Assert.Equal(DungeonTuning.LookaheadDistance, camera.X - 640f, 0.5f);
        Assert.Equal(360f, camera.Y, 0.5f);
    }

    [Fact]
    public void Lookahead_relaxes_when_the_input_stops()
    {
        var camera = NewCamera();
        for (var i = 0; i < 300; i++)
            camera.Update(Dt, 640f, 360f, 1f, 0f);
        Assert.Equal(DungeonTuning.LookaheadDistance, camera.X - 640f, 0.5f);

        for (var i = 0; i < 120; i++)
            camera.Update(Dt, 640f, 360f, 0f, 0f);
        Assert.InRange(MathF.Abs(camera.X - 640f), 0f, 1f);
    }

    [Fact]
    public void The_camera_is_clamped_to_the_world()
    {
        var camera = NewCamera();

        // Player hugging the top-left corner: the view still covers only world pixels.
        for (var i = 0; i < 600; i++)
            camera.Update(Dt, 0f, 0f, -1f, -1f);
        Assert.InRange(camera.X, DungeonTuning.CameraViewWidth / 2f, DungeonTuning.WorldWidth - DungeonTuning.CameraViewWidth / 2f);
        Assert.InRange(camera.Y, DungeonTuning.CameraViewHeight / 2f, DungeonTuning.WorldHeight - DungeonTuning.CameraViewHeight / 2f);
    }

    [Fact]
    public void Shake_decays_exponentially_with_the_authored_rate()
    {
        var camera = NewCamera();
        camera.AddShake(DungeonTuning.ShakeOnKill);
        Assert.Equal(DungeonTuning.ShakeOnKill, camera.ShakeMagnitude, 3f);

        // One authored half-life later, the magnitude is exactly half.
        var halfLife = MathF.Log(2f) / DungeonTuning.ShakeDecayRate;
        camera.Update(halfLife, 640f, 360f, 0f, 0f);
        Assert.Equal(DungeonTuning.ShakeOnKill / 2f, camera.ShakeMagnitude, 2f);
    }

    [Fact]
    public void Shake_offsets_are_bounded_by_the_magnitude()
    {
        var camera = NewCamera();
        camera.AddShake(DungeonTuning.ShakeOnPlayerDown);

        for (var i = 0; i < 60; i++)
        {
            camera.Update(Dt, 640f, 360f, 0f, 0f);
            var offset = MathF.Sqrt(camera.ShakeX * camera.ShakeX + camera.ShakeY * camera.ShakeY);
            Assert.InRange(offset, 0f, camera.ShakeMagnitude + 0.001f);
        }
    }

    [Fact]
    public void Shake_adds_instead_of_resetting()
    {
        var camera = NewCamera();
        camera.AddShake(DungeonTuning.ShakeOnDash);
        camera.AddShake(DungeonTuning.ShakeOnKill);
        Assert.Equal(DungeonTuning.ShakeOnDash + DungeonTuning.ShakeOnKill, camera.ShakeMagnitude, 3f);
    }

    [Fact]
    public void Shake_bursts_capped_at_the_authored_ceiling()
    {
        var camera = NewCamera();

        // A dense pack kills chasers every beat; the bursts stack but the magnitude never
        // rides past the authored ceiling, so the screen settles between hits instead of
        // shaking permanently.
        for (var i = 0; i < 20; i++)
            camera.AddShake(DungeonTuning.ShakeOnKill);

        Assert.Equal(DungeonTuning.ShakeMagnitudeCap, camera.ShakeMagnitude, 3f);
    }
}
