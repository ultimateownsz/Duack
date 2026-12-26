using System;
using Duack.Sample.Dungeon;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the dash: a fixed burst velocity for the authored duration, cooldown-gated re-dashes,
/// i-frames that outlast the burst, and the last-facing fallback when no input is held (#286).
/// </summary>
public class DungeonDashTests
{
    private const float Dt = 1f / 60f;

    // Dash is not free anymore: every dash pin runs on a run that bought it (#296).
    private static DungeonController NewGame() => DungeonTestPlay.NewDashingGame();

    /// <summary>Speed in world units per second, read from the position delta of one step.</summary>
    private static float Speed(DungeonController game, in DungeonInput input)
    {
        var (x0, y0) = (game.PlayerX, game.PlayerY);
        game.Update(Dt, input);
        var dx = game.PlayerX - x0;
        var dy = game.PlayerY - y0;
        return MathF.Sqrt(dx * dx + dy * dy) / Dt;
    }

    [Fact]
    public void Dash_bursts_at_the_fixed_speed_for_the_authored_duration()
    {
        var game = NewGame();
        var dash = new DungeonInput(1f, 0f, Dash: true);

        // First dash frame: the burst is the authored dash speed, not a walk-speed step.
        var burst = Speed(game, dash);
        Assert.Equal(DungeonTuning.DashSpeed, burst, 0.5f);

        // Every frame of the burst stays at the fixed speed, and the burst lasts the
        // authored duration (within a frame of float drift at 60 fps).
        var dashFrames = (int)MathF.Round(DungeonTuning.DashDurationSeconds / Dt);
        var frames = 1;
        var idle = new DungeonInput(0f, 0f, Dash: false);
        while (game.PlayerDashing && frames < 30)
        {
            Assert.Equal(DungeonTuning.DashSpeed, Speed(game, dash), 0.5f);
            frames++;
        }
        Assert.False(game.PlayerDashing);
        Assert.InRange(frames, dashFrames - 1, dashFrames + 1);

        // Then walk takes over at the authored walk speed.
        var next = Speed(game, new DungeonInput(1f, 0f, Dash: false));
        Assert.Equal(game.EffectiveWalkSpeed, next, 0.5f);
    }

    [Fact]
    public void Dash_respects_the_authored_cooldown()
    {
        var game = NewGame();
        var dash = new DungeonInput(1f, 0f, Dash: true);
        game.Update(Dt, dash);
        Assert.True(game.PlayerDashing);

        // Let the burst finish; the cooldown is still running.
        var idle = new DungeonInput(0f, 0f, Dash: false);
        for (var i = 0; i < (int)MathF.Round(DungeonTuning.DashDurationSeconds / Dt); i++)
            game.Update(Dt, idle);
        Assert.False(game.PlayerDashing);

        // A request now, inside the cooldown, does nothing: the player walks, not bursts.
        var x0 = game.PlayerX;
        game.Update(Dt, dash);
        Assert.False(game.PlayerDashing);
        Assert.InRange(game.PlayerX - x0, 0f, game.EffectiveWalkSpeed * Dt + 0.001f);

        // Past the cooldown: the next request fires again.
        for (var i = 0; i < (int)MathF.Ceiling(DungeonTuning.DashCooldownSeconds / Dt) + 2; i++)
            game.Update(Dt, idle);
        game.Update(Dt, dash);
        Assert.True(game.PlayerDashing);
    }

    [Fact]
    public void Dash_with_no_input_goes_in_the_last_facing()
    {
        var game = NewGame();

        // Walk right to set the facing, then release and dash into stillness.
        var right = new DungeonInput(1f, 0f, Dash: false);
        for (var i = 0; i < 30; i++)
            game.Update(Dt, right);
        var (x0, y0) = (game.PlayerX, game.PlayerY);
        for (var i = 0; i < 30; i++)
            game.Update(Dt, new DungeonInput(0f, 0f, Dash: false));

        game.Update(Dt, new DungeonInput(0f, 0f, Dash: true));
        Assert.True(game.PlayerDashing);
        Assert.True(game.PlayerX > x0, "dash must carry the last facing (+X)");
        Assert.Equal(y0, game.PlayerY);
    }

    [Fact]
    public void Dash_i_frames_outlast_the_burst()
    {
        var game = NewGame();

        // Walk to build a facing, then dash once and hold nothing afterwards.
        var right = new DungeonInput(1f, 0f, Dash: false);
        for (var i = 0; i < 30; i++)
            game.Update(Dt, right);
        game.Update(Dt, new DungeonInput(1f, 0f, Dash: true));

        // Ride the burst out.
        var wait = new DungeonInput(0f, 0f, Dash: false);
        var guard = 0;
        while (game.PlayerDashing && guard++ < 30)
            game.Update(Dt, wait);

        // The burst has ended but the i-frame window is still up.
        Assert.False(game.PlayerDashing);
        Assert.True(game.PlayerInvulnerable);

        // Wait out the rest of the i-frames: protection expires, well after the burst did.
        for (var i = 0; i < (int)MathF.Ceiling(DungeonTuning.DashIFrameSeconds / Dt) + 2; i++)
            game.Update(Dt, wait);
        Assert.False(game.PlayerInvulnerable);
    }
}
