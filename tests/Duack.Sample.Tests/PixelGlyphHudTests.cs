using System.Linq;
using Duack.Sample.HoardArena;

namespace Duack.Sample.Tests;

/// <summary>
/// Headless pins for the no-asset pixel-glyph HUD renderer (#275): the digit, text, and
/// voice-slot drawing salvaged out of the button-only concurrency sample's <c>Game1</c> into
/// the arena's engine-free core, so the on-screen active-voice counter could ride it and later
/// portfolio samples can borrow the same placeholder-mode renderer. Pinned on the emitted
/// rectangle list — engine heads translate these rectangles into sprite draws, nothing else.
/// </summary>
public class PixelGlyphHudTests
{
    private static readonly HudColor Ink = HudColor.White;

    [Fact]
    public void A_digit_emits_one_rectangle_per_lit_segment_of_the_seven_segment_shape()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.Digit(100, 50, 28, 8, Ink); // 8 lights every segment

        var rects = hud.Frame;
        Assert.Equal(7, rects.Count);
        Assert.All(rects, r =>
        {
            Assert.Equal(Ink, r.Color);
            Assert.True(r.Width > 0);
            Assert.True(r.Height > 0);
        });

        // All rects sit inside the digit's bounding box at (100, 50) with size 28.
        Assert.All(rects, r =>
        {
            Assert.True(r.X >= 100 && r.X + r.Width <= 128);
            Assert.True(r.Y >= 50 && r.Y + r.Height <= 78);
        });
    }

    [Fact]
    public void A_digit_zero_omits_only_the_middle_segment()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.Digit(0, 0, 28, 0, Ink);

        Assert.Equal(6, hud.Frame.Count);
    }

    [Fact]
    public void The_counter_renders_a_two_digit_readout_of_the_value()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.Counter(10, 20, 28, 8, Ink); // "08" — the concurrency sample's zero-padded shape

        Assert.Equal(13, hud.Frame.Count); // 6 segments for '0' + 7 for '8'
        Assert.All(hud.Frame, r => Assert.True(r.X >= 10));
    }

    [Fact]
    public void The_counter_clamps_to_two_digits_so_a_overflowing_count_cannot_overflow_the_screen()
    {
        var hud99 = new PixelGlyphHud();
        hud99.Begin();
        hud99.Counter(10, 20, 28, 99, Ink);

        var hudClamped = new PixelGlyphHud();
        hudClamped.Begin();
        hudClamped.Counter(10, 20, 28, 1234, Ink);

        Assert.Equal(hud99.Frame, hudClamped.Frame);
    }

    [Fact]
    public void Voice_slots_draw_one_bar_per_cap_slot_with_the_active_voices_filled()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.VoiceSlots(20, 300, slotWidth: 30, slotHeight: 12, gap: 4,
            activeVoices: 5, cap: 8, filled: HudColor.OrangeRed, empty: Ink);

        var slots = hud.Frame;
        Assert.Equal(8, slots.Count);

        // The first five bars carry the filled color, the resting three the empty color.
        for (var i = 0; i < slots.Count; i++)
            Assert.Equal(i < 5 ? HudColor.OrangeRed : Ink, slots[i].Color);

        // Bars advance left to right without overlapping: each starts after the previous ends.
        for (var i = 1; i < slots.Count; i++)
            Assert.True(slots[i].X >= slots[i - 1].X + slots[i - 1].Width);
    }

    [Fact]
    public void Voice_slots_fill_exactly_as_many_bars_as_active_voices()
    {
        for (var active = 0; active <= 8; active++)
        {
            var hud = new PixelGlyphHud();
            hud.Begin();
            hud.VoiceSlots(0, 0, 30, 12, 4, active, cap: 8, HudColor.OrangeRed, HudColor.White);

            var filledCount = hud.Frame.Count(r => r.Color == HudColor.OrangeRed);
            Assert.Equal(active, filledCount);
        }
    }

    [Fact]
    public void Glyph_text_draws_each_letter_and_measures_its_width()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        var width = hud.MeasureText("WAVE", scale: 2);
        hud.Text(0, 0, 2, "WAVE", Ink);

        // Four letters advance 4 columns each at scale 2, minus the trailing gap.
        Assert.Equal(4 * 4 * 2 - 2, width);
        Assert.All(hud.Frame, r =>
        {
            Assert.True(r.X >= 0 && r.X < width);
            Assert.True(r.Y >= 0 && r.Y < 5 * 2);
        });
    }

    [Fact]
    public void Number_draws_a_left_aligned_run_of_digits_advancing_one_width_per_digit()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.Number(10, 0, 28, 123, Ink); // '1' = 2 segments, '2' = 5, '3' = 5

        var rects = hud.Frame;
        Assert.Equal(12, rects.Count);
        Assert.All(rects, r =>
        {
            Assert.True(r.X >= 10);
            Assert.True(r.X + r.Width <= 10 + 2 * (28 + 4) + 28); // inside the third digit's cell
        });
    }

    [Fact]
    public void Number_clamps_negatives_to_zero()
    {
        var hudZero = new PixelGlyphHud();
        hudZero.Begin();
        hudZero.Number(0, 0, 28, 0, Ink);

        var hudNegative = new PixelGlyphHud();
        hudNegative.Begin();
        hudNegative.Number(0, 0, 28, -5, Ink);

        Assert.Equal(hudZero.Frame, hudNegative.Frame);
    }

    [Fact]
    public void A_button_draws_its_panel_first_with_the_label_centered_inside()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        hud.Button(0, 0, 150, 44, "PLAY", HudColor.Black, HudColor.White);

        var panel = hud.Frame[0];
        Assert.Equal(new HudRect(0, 0, 150, 44, HudColor.Black), panel);

        var label = hud.Frame.Skip(1).ToList();
        Assert.NotEmpty(label);
        var minX = label.Min(r => r.X);
        var maxX = label.Max(r => r.X + r.Width);
        var minY = label.Min(r => r.Y);
        var maxY = label.Max(r => r.Y + r.Height);

        // Centered within one glyph step: the label advance is a whole multiple of the glyph
        // cell, so exact centering on 75/22 is not always reachable.
        Assert.True(Math.Abs((minX + maxX) / 2 - 75) <= 3);
        Assert.True(Math.Abs((minY + maxY) / 2 - 22) <= 3);
    }

    [Fact]
    public void Unknown_characters_are_skipped_and_measure_zero_width()
    {
        var hud = new PixelGlyphHud();
        hud.Begin();

        var width = hud.MeasureText("W?", scale: 1);
        hud.Text(0, 0, 1, "W?", Ink);

        // Only 'W' draws; the unknown '?' is skipped entirely.
        Assert.Equal(1 * 4 * 1 - 1, width);
        Assert.NotEmpty(hud.Frame);
    }
}
