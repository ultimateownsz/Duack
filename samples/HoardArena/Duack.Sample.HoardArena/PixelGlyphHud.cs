using System;
using System.Collections.Generic;

namespace Duack.Sample.HoardArena;

/// <summary>A color the engine-free HUD renderer emits; the heads translate it to their own.</summary>
public readonly record struct HudColor(byte R, byte G, byte B, byte A)
{
    public static readonly HudColor White = new(255, 255, 255, 255);

    /// <summary>Translucent black: the readout panel behind a digit counter.</summary>
    public static readonly HudColor Black = new(0, 0, 0, 180);

    public static readonly HudColor Lime = new(0, 255, 0, 255);

    public static readonly HudColor OrangeRed = new(255, 69, 0, 255);

    /// <summary>Faint white: the unfilled voice-slot bar.</summary>
    public static readonly HudColor Dim = new(255, 255, 255, 60);
}

/// <summary>One axis-aligned rectangle the HUD renderer emits, in logical screen pixels.</summary>
public readonly record struct HudRect(int X, int Y, int Width, int Height, HudColor Color);

/// <summary>
/// The no-asset pixel-glyph HUD renderer: 3x5 glyphs, seven-segment digits, and voice-slot
/// bars drawn as plain rectangles, so a sample needs no font asset or engine type to show a
/// counter. Salvaged out of the button-only concurrency sample's <c>Game1</c> so the arena's
/// visible active-voice counter could ride it and later portfolio samples borrow the same
/// placeholder-mode renderer (#275); the renderer emits rectangles and the engine heads draw
/// them — every layout decision lives here, headlessly pinned by <c>Duack.Sample.Tests</c>.
/// </summary>
public sealed class PixelGlyphHud
{
    private readonly List<HudRect> _frame = new();

    /// <summary>The rectangles emitted since the last <see cref="Begin"/>; draw these in order.</summary>
    public IReadOnlyList<HudRect> Frame => _frame;

    /// <summary>Clears the frame; call once before the draw pass that follows.</summary>
    public void Begin() => _frame.Clear();

    /// <summary>The width <paramref name="text"/> occupies when drawn at the given scale: one
    /// 3-wide glyph plus a 1-column gap per recognized character, minus the trailing gap.</summary>
    public int MeasureText(string text, int scale)
    {
        var glyphs = 0;
        foreach (var c in text)
        {
            if (Glyphs.ContainsKey(c))
                glyphs++;
        }

        return glyphs > 0 ? glyphs * 4 * scale - scale : 0;
    }

    /// <summary>Draws a string of pixel glyphs; unrecognized characters are skipped.</summary>
    public void Text(int x, int y, int scale, string text, HudColor color)
    {
        foreach (var c in text)
        {
            if (Glyphs.TryGetValue(c, out var rows))
                DrawGlyphRows(x, y, scale, rows, color);
            x += 4 * scale;
        }
    }

    /// <summary>Draws one seven-segment digit; <paramref name="digit"/> outside 0-9 draws nothing.</summary>
    public void Digit(int x, int y, int size, int digit, HudColor color)
    {
        var seg = Math.Max(2, size / 7);
        var on = digit switch
        {
            0 => new[] { true, true, true, false, true, true, true },
            1 => new[] { false, false, true, false, false, true, false },
            2 => new[] { true, false, true, true, true, false, true },
            3 => new[] { true, false, true, true, false, true, true },
            4 => new[] { false, true, true, true, false, true, false },
            5 => new[] { true, true, false, true, false, true, true },
            6 => new[] { true, true, false, true, true, true, true },
            7 => new[] { true, false, true, false, false, true, false },
            8 => new[] { true, true, true, true, true, true, true },
            9 => new[] { true, true, true, true, false, true, true },
            _ => new[] { false, false, false, false, false, false, false },
        };
        if (on[0]) Emit(x + seg, y, size - 2 * seg, seg, color);
        if (on[1]) Emit(x, y + seg, seg, size / 2 - seg, color);
        if (on[2]) Emit(x + size - seg, y + seg, seg, size / 2 - seg, color);
        if (on[3]) Emit(x + seg, y + size / 2, size - 2 * seg, seg, color);
        if (on[4]) Emit(x, y + size / 2 + seg, seg, size / 2 - seg, color);
        if (on[5]) Emit(x + size - seg, y + size / 2 + seg, seg, size / 2 - seg, color);
        if (on[6]) Emit(x + seg, y + size - seg, size - 2 * seg, seg, color);
    }

    /// <summary>
    /// Draws a zero-padded two-digit readout (the shape the concurrency sample used for its
    /// active-voice counter), clamped to 99 so an overflowing count cannot overflow the screen.
    /// </summary>
    public void Counter(int x, int y, int digitSize, int value, HudColor color)
    {
        var clamped = Math.Clamp(value, 0, 99);
        Digit(x, y, digitSize, clamped / 10, color);
        Digit(x + digitSize + 8, y, digitSize, clamped % 10, color);
    }

    /// <summary>
    /// Draws a non-negative integer as a left-aligned run of seven-segment digits (negative
    /// values clamp to zero), advancing one digit-width-plus-gap per digit.
    /// </summary>
    public void Number(int x, int y, int size, int value, HudColor color)
    {
        foreach (var c in Math.Max(0, value).ToString())
        {
            Digit(x, y, size, c - '0', color);
            x += size + 4;
        }
    }

    /// <summary>Draws a filled button with a centered pixel-glyph label (no font asset needed).</summary>
    public void Button(int x, int y, int width, int height, string label, HudColor panel, HudColor labelColor)
    {
        Emit(x, y, width, height, panel);
        const int scale = 3;
        var textWidth = MeasureText(label, scale);
        var textHeight = 5 * scale;
        Text(x + (width - textWidth) / 2, y + (height - textHeight) / 2, scale, label, labelColor);
    }

    /// <summary>
    /// Draws one bar per capped voice slot, left to right: the first <paramref name="activeVoices"/>
    /// bars in <paramref name="filled"/>, the rest in <paramref name="empty"/> — a cap made
    /// visible even without listening.
    /// </summary>
    public void VoiceSlots(
        int x, int y, int slotWidth, int slotHeight, int gap,
        int activeVoices, int cap, HudColor filled, HudColor empty)
    {
        for (var i = 0; i < cap; i++)
            Emit(x + i * (slotWidth + gap), y, slotWidth, slotHeight, i < activeVoices ? filled : empty);
    }

    private void DrawGlyphRows(int x, int y, int scale, byte[] rows, HudColor color)
    {
        for (var row = 0; row < rows.Length; row++)
        for (var col = 0; col < 3; col++)
        {
            if ((rows[row] & (1 << (2 - col))) == 0)
                continue;
            Emit(x + col * scale, y + row * scale, scale, scale, color);
        }
    }

    private void Emit(int x, int y, int width, int height, HudColor color) =>
        _frame.Add(new HudRect(x, y, width, height, color));

    /// <summary>3x5 pixel glyphs (bit 2 = left column), the letters the HUD labels need.</summary>
    private static readonly IReadOnlyDictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
    {
        ['A'] = new byte[] { 0b111, 0b101, 0b111, 0b101, 0b101 },
        ['B'] = new byte[] { 0b111, 0b101, 0b110, 0b101, 0b111 },
        ['C'] = new byte[] { 0b111, 0b100, 0b100, 0b100, 0b111 },
        ['D'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b110 },
        ['E'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b111 },
        ['I'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b111 },
        ['L'] = new byte[] { 0b100, 0b100, 0b100, 0b100, 0b111 },
        ['M'] = new byte[] { 0b101, 0b111, 0b111, 0b101, 0b101 },
        ['N'] = new byte[] { 0b101, 0b111, 0b111, 0b111, 0b101 },
        ['O'] = new byte[] { 0b111, 0b101, 0b101, 0b101, 0b111 },
        ['P'] = new byte[] { 0b111, 0b101, 0b111, 0b100, 0b100 },
        ['R'] = new byte[] { 0b111, 0b101, 0b110, 0b101, 0b101 },
        ['S'] = new byte[] { 0b111, 0b100, 0b111, 0b001, 0b111 },
        ['T'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b010 },
        ['U'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b111 },
        ['V'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b010 },
        ['W'] = new byte[] { 0b101, 0b101, 0b111, 0b111, 0b101 },
        ['Y'] = new byte[] { 0b101, 0b101, 0b010, 0b010, 0b010 },
    };
}
