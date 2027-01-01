namespace Duack.Sample.Crossfade;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

/// <summary>A glyph's cell in the atlas page and its placement metrics, as authored by the .fnt.</summary>
public readonly record struct BmGlyph(
    char Id,
    int X,
    int Y,
    int Width,
    int Height,
    int XOffset,
    int YOffset,
    int XAdvance);

/// <summary>
/// A bitmap font in the BMFont text format (the <c>.fnt</c> AngleScript-style text format the
/// KernSmith-generated HUD font uses): header metrics, one atlas page, per-glyph cells and
/// optional kerning pairs. Parsing is line-and-token based with no reflection or JSON, so it
/// survives AOT/trimming on the web head; unknown lines and keys are ignored so newer emitter
/// versions stay readable.
/// </summary>
public sealed class BmFont
{
    private readonly Dictionary<char, BmGlyph> _glyphs;
    private readonly Dictionary<(char First, char Second), int> _kernings;

    private BmFont(int lineHeight, int baseLine, int pageWidth, int pageHeight, string pageFile,
        Dictionary<char, BmGlyph> glyphs, Dictionary<(char, char), int> kernings)
    {
        LineHeight = lineHeight;
        Base = baseLine;
        PageWidth = pageWidth;
        PageHeight = pageHeight;
        PageFile = pageFile;
        _glyphs = glyphs;
        _kernings = kernings;
    }

    /// <summary>Distance in pixels between the tops of consecutive lines.</summary>
    public int LineHeight { get; }

    /// <summary>Distance from a line's top to the baseline; glyph <c>YOffset</c> is relative to the line's top.</summary>
    public int Base { get; }

    /// <summary>The atlas page's pixel size.</summary>
    public int PageWidth { get; }

    public int PageHeight { get; }

    /// <summary>The atlas image file name of page 0, resolved next to the .fnt by the loader.</summary>
    public string PageFile { get; }

    public bool TryGetGlyph(char id, out BmGlyph glyph) => _glyphs.TryGetValue(id, out glyph);

    /// <summary>The kerning offset to apply between two neighboring glyphs; 0 when the font pairs none.</summary>
    public int Kerning(char first, char second) =>
        _kernings.TryGetValue((first, second), out var amount) ? amount : 0;

    public static BmFont Parse(TextReader reader)
    {
        int lineHeight = 0, baseLine = 0, pageWidth = 0, pageHeight = 0;
        string pageFile = "";
        var glyphs = new Dictionary<char, BmGlyph>();
        var kernings = new Dictionary<(char, char), int>();

        var lineNumber = 0;
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            var tokens = Tokenize(line);
            if (tokens.Count == 0)
                continue;

            switch (tokens[0].Key)
            {
                case "common":
                    lineHeight = Int(tokens, "lineHeight", lineNumber);
                    baseLine = Int(tokens, "base", lineNumber);
                    pageWidth = Int(tokens, "scaleW", lineNumber);
                    pageHeight = Int(tokens, "scaleH", lineNumber);
                    break;
                case "page":
                    if (Int(tokens, "id", lineNumber) == 0)
                        pageFile = Text(tokens, "file", lineNumber);
                    break;
                case "char":
                    var glyph = new BmGlyph(
                        (char)UInt(tokens, "id", lineNumber),
                        Int(tokens, "x", lineNumber),
                        Int(tokens, "y", lineNumber),
                        Int(tokens, "width", lineNumber),
                        Int(tokens, "height", lineNumber),
                        Int(tokens, "xoffset", lineNumber),
                        Int(tokens, "yoffset", lineNumber),
                        Int(tokens, "xadvance", lineNumber));
                    glyphs[glyph.Id] = glyph;
                    break;
                case "kerning":
                    kernings[((char)UInt(tokens, "first", lineNumber), (char)UInt(tokens, "second", lineNumber))] =
                        Int(tokens, "amount", lineNumber);
                    break;
            }
        }

        return new BmFont(lineHeight, baseLine, pageWidth, pageHeight, pageFile, glyphs, kernings);
    }

    private static List<(string Key, string Value)> Tokenize(string line)
    {
        var tokens = new List<(string, string)>();
        var index = 0;
        while (index < line.Length)
        {
            while (index < line.Length && char.IsWhiteSpace(line[index]))
                index++;
            if (index >= line.Length)
                break;
            var start = index;
            while (index < line.Length && !char.IsWhiteSpace(line[index]))
                index++;
            var token = line[start..index];
            var equals = token.IndexOf('=');
            tokens.Add(equals < 0 ? (token, "") : (token[..equals], Unquote(token[(equals + 1)..])));
        }
        return tokens;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && value[0] == '"' && value[^1] == '"' ? value[1..^1] : value;

    private static string Value(List<(string Key, string Value)> tokens, string key, int lineNumber)
    {
        foreach (var (candidateKey, candidateValue) in tokens)
            if (candidateKey == key)
                return candidateValue;
        throw new FormatException($"BMFont line {lineNumber}: missing '{key}'");
    }

    private static int Int(List<(string Key, string Value)> tokens, string key, int lineNumber)
    {
        try
        {
            return int.Parse(Value(tokens, key, lineNumber), CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            throw new FormatException($"BMFont line {lineNumber}: '{key}' is not an integer");
        }
    }

    private static uint UInt(List<(string Key, string Value)> tokens, string key, int lineNumber)
    {
        try
        {
            return uint.Parse(Value(tokens, key, lineNumber), CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            throw new FormatException($"BMFont line {lineNumber}: '{key}' is not an unsigned integer");
        }
    }

    private static string Text(List<(string Key, string Value)> tokens, string key, int lineNumber) =>
        Value(tokens, key, lineNumber);
}
