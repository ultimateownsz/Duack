using Duack.Sample.Core;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins experiment 10's engine-free half (the two-worlds beatmatch prototype's
/// acceptance criteria, design/experiments/10-two-worlds-beatmatch-puzzle.md):
/// tile solidity gated on the duck-pulled effective fade, and the midpoint hold
/// that opens the beatmatch riddle's gate. The live-vs-authored pitch variant,
/// the per-head runs and the by-ear parity check stay with the experiment.
/// </summary>
public class TwoWorldsTests
{
    private const string Room1 =
        """
        ..........
        .AA...BB..
        .AA...BB..
        .AA...BB..
        ..........
        """;

    private static TwoWorldsRoom Room() => TwoWorldsRoom.Parse(
        "..........",
        ".AA...BB..",
        ".AA...BB..",
        ".AA...BB..",
        "..........");

    [Fact]
    public void Parse_reads_the_room_grid()
    {
        var room = Room();

        Assert.Equal(10, room.Columns);
        Assert.Equal(5, room.Rows);
        Assert.Equal(TileWorld.A, room.WorldAt(1, 1));
        Assert.Equal(TileWorld.B, room.WorldAt(6, 1));
        Assert.Null(room.WorldAt(0, 0));
    }

    [Fact]
    public void B_tiles_solid_at_and_above_seventy_percent_toward_B()
    {
        var room = Room();

        Assert.False(room.IsSolid(6, 1, 0.69));
        Assert.True(room.IsSolid(6, 1, 0.70));
        Assert.True(room.IsSolid(6, 1, 1.0));
    }

    [Fact]
    public void A_tiles_solid_at_and_below_thirty_percent()
    {
        var room = Room();

        Assert.True(room.IsSolid(1, 1, 0.30));
        Assert.False(room.IsSolid(1, 1, 0.31));
    }

    [Fact]
    public void Empty_tiles_and_out_of_bounds_are_always_solid()
    {
        var room = Room();

        Assert.False(room.IsSolid(0, 0, 0.5));
        Assert.False(room.IsSolid(0, 0, 0.0));
        Assert.True(room.IsSolid(-1, 0, 0.0));
        Assert.True(room.IsSolid(10, 0, 0.0));
        Assert.True(room.IsSolid(5, -1, 0.0));
        Assert.True(room.IsSolid(5, 5, 0.0));
    }

    [Fact]
    public void A_duck_pulls_the_effective_fade_back_toward_A()
    {
        var mix = new TwoWorldsMix();

        mix.Update(isTransitioning: true, transitionProgress: 0.8, duckRatio: 0.5, dtSeconds: 0.016);

        Assert.Equal(0.4, mix.EffectiveProgress, 10);
        var room = Room();
        Assert.False(room.IsSolid(6, 1, mix.EffectiveProgress));
        Assert.False(room.IsSolid(1, 1, mix.EffectiveProgress));
        Assert.True(room.IsSolid(6, 1, 0.8));
    }

    [Fact]
    public void A_hard_duck_pulls_the_fade_into_world_A_s_solid_band()
    {
        var mix = new TwoWorldsMix();

        mix.Update(isTransitioning: true, transitionProgress: 0.8, duckRatio: 0.65, dtSeconds: 0.016);

        Assert.Equal(0.28, mix.EffectiveProgress, 10);
        var room = Room();
        Assert.True(room.IsSolid(1, 1, mix.EffectiveProgress));
        Assert.False(room.IsSolid(6, 1, mix.EffectiveProgress));
    }

    [Fact]
    public void Effective_progress_clamps()
    {
        var mix = new TwoWorldsMix();

        mix.Update(true, 1.0, 0.5, 0.016);
        Assert.Equal(0.5, mix.EffectiveProgress, 10);

        mix.Update(true, 0.5, 1.5, 0.016);
        Assert.Equal(0.0, mix.EffectiveProgress, 10);
    }

    [Fact]
    public void The_midpoint_hold_accumulates_and_opens_the_riddle_gate()
    {
        var mix = new TwoWorldsMix();
        var hold = TwoWorldsMix.HoldSeconds;
        var step = hold / 3;

        mix.Update(true, 0.52, 0.0, step);
        Assert.True(mix.OnTheMidpointHold);
        Assert.Equal(step, mix.MidpointHoldSeconds, 10);
        Assert.False(mix.RiddleGateOpen);

        mix.Update(true, 0.52, 0.0, step);
        mix.Update(true, 0.52, 0.0, step);
        Assert.True(mix.RiddleGateOpen);
    }

    [Fact]
    public void Leaving_the_midpoint_band_resets_the_hold()
    {
        var mix = new TwoWorldsMix();

        mix.Update(true, 0.52, 0.0, TwoWorldsMix.HoldSeconds - 0.1);
        mix.Update(true, 0.8, 0.0, 0.016);
        Assert.Equal(0.0, mix.MidpointHoldSeconds, 10);

        mix.Update(true, 0.8, 0.0, TwoWorldsMix.HoldSeconds);
        Assert.False(mix.RiddleGateOpen);
    }

    [Fact]
    public void A_duck_under_the_fade_keeps_the_hold_alive()
    {
        var mix = new TwoWorldsMix();

        mix.Update(true, 0.9, 0.4, TwoWorldsMix.HoldSeconds);

        Assert.Equal(0.54, mix.EffectiveProgress, 10);
        Assert.True(mix.OnTheMidpointHold);
        Assert.True(mix.RiddleGateOpen);
    }

    [Fact]
    public void The_gate_stays_open_once_solved()
    {
        var mix = new TwoWorldsMix();

        mix.Update(true, 0.5, 0.0, TwoWorldsMix.HoldSeconds);
        Assert.True(mix.RiddleGateOpen);

        mix.Update(true, 0.0, 0.0, 0.016);
        Assert.True(mix.RiddleGateOpen);
    }
}
