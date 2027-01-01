namespace Duack.Sample.Crossfade;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>One glyph placed for drawing: the quad's top-left in layout space plus its atlas cell.</summary>
public readonly record struct BmGlyphPlacement(char Character, int X, int Y, BmGlyph Glyph);

/// <summary>A laid-out text run: positioned glyphs ready to draw as atlas quads, plus the measured size.</summary>
public sealed class BmFontTextLayout
{
    public static readonly BmFontTextLayout Empty = new([], 0, 0);

    public BmFontTextLayout(IReadOnlyList<BmGlyphPlacement> glyphs, int width, int height)
    {
        Glyphs = glyphs;
        Width = width;
        Height = height;
    }

    public IReadOnlyList<BmGlyphPlacement> Glyphs { get; }

    /// <summary>Widest laid-out line's advance in pixels.</summary>
    public int Width { get; }

    /// <summary>Line count times the font's line height; 0 for empty text.</summary>
    public int Height { get; }
}

/// <summary>
/// Lays text out on a <see cref="BmFont"/>: pen advance over glyph metrics, newlines, optional
/// greedy word wrap at a pixel width, and kerning between neighbors. Glyphs the font does not
/// carry fall back to <c>?</c> and are skipped when that is missing too, so an incomplete atlas
/// degrades instead of throwing at draw time.
/// </summary>
public static class BmFontText
{
    public static BmFontTextLayout Layout(BmFont font, string text, int? wrapWidth = null)
    {
        if (string.IsNullOrEmpty(text))
            return BmFontTextLayout.Empty;

        var lines = SplitLines(text);
        if (wrapWidth is > 0)
            lines = WrapLines(font, lines, wrapWidth.Value);

        var placements = new List<BmGlyphPlacement>();
        var width = 0;
        for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            var lineTop = lineIndex * font.LineHeight;
            var penX = 0;
            char previous = '\0';
            foreach (var ch in lines[lineIndex])
            {
                if (!font.TryGetGlyph(Fallback(font, ch), out var glyph))
                    continue;
                penX += font.Kerning(previous, ch);
                placements.Add(new BmGlyphPlacement(ch, penX + glyph.XOffset, lineTop + glyph.YOffset, glyph));
                penX += glyph.XAdvance;
                previous = ch;
            }

            width = Math.Max(width, penX);
        }

        return new BmFontTextLayout(placements, width, lines.Count * font.LineHeight);
    }

    private static char Fallback(BmFont font, char ch) =>
        font.TryGetGlyph(ch, out _) ? ch : '?';

    private static List<string> SplitLines(string text) =>
        text.Split('\n').ToList();

    private static List<string> WrapLines(BmFont font, List<string> lines, int wrapWidth)
    {
        var wrapped = new List<string>();
        foreach (var line in lines)
        {
            var words = line.Split(' ');
            var current = "";
            foreach (var word in words)
            {
                var candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && Measure(font, candidate) > wrapWidth)
                {
                    wrapped.Add(current);
                    current = word;
                }
                else
                {
                    current = candidate;
                }
            }

            wrapped.Add(current);
        }

        return wrapped;
    }

    private static int Measure(BmFont font, string text)
    {
        var width = 0;
        char previous = '\0';
        foreach (var ch in text)
        {
            if (!font.TryGetGlyph(ch, out var glyph))
                continue;
            width += glyph.XAdvance + font.Kerning(previous, ch);
            previous = ch;
        }

        return width;
    }
}
