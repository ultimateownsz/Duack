using System.Globalization;
using Duack.Sample.Core;
using Duack.Sample.Story.Core;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the HUD text recipe's engine-free half: the BMFont text-format parser and the text
/// layout both sample heads share, plus the contract that the committed atlas covers every
/// character the sample's user-facing strings use. The rendering half (SpriteBatch quads from
/// the atlas texture) is per-head glue with no headless test surface.
/// </summary>
public class BmFontTests
{
    private const string MinimalFont =
        """
        info face=test size=18 bold=0 italic=0 unicode=1
        common lineHeight=23 base=18 scaleW=128 scaleH=64 pages=1 packed=0
        page id=0 file="hud.png"
        chars count=3
        char id=65 x=0 y=0 width=12 height=13 xoffset=0 yoffset=5 xadvance=12 page=0 chnl=15
        char id=103 x=13 y=0 width=10 height=14 xoffset=1 yoffset=8 xadvance=11 page=0 chnl=15
        char id=32 x=0 y=0 width=0 height=0 xoffset=0 yoffset=0 xadvance=6 page=0 chnl=15
        """;

    private static BmFont Parse(string text)
    {
        using var reader = new StringReader(text);
        return BmFont.Parse(reader);
    }

    [Fact]
    public void Parse_reads_the_header_page_and_glyphs()
    {
        var font = Parse(MinimalFont);

        Assert.Equal(23, font.LineHeight);
        Assert.Equal(18, font.Base);
        Assert.Equal(128, font.PageWidth);
        Assert.Equal(64, font.PageHeight);
        Assert.Equal("hud.png", font.PageFile);

        Assert.True(font.TryGetGlyph('A', out var a));
        Assert.Equal(0, a.X);
        Assert.Equal(0, a.Y);
        Assert.Equal(12, a.Width);
        Assert.Equal(13, a.Height);
        Assert.Equal(0, a.XOffset);
        Assert.Equal(5, a.YOffset);
        Assert.Equal(12, a.XAdvance);

        Assert.True(font.TryGetGlyph('g', out var g));
        Assert.Equal(13, g.X);
        Assert.Equal(8, g.YOffset);
    }

    [Fact]
    public void Parse_ignores_unknown_lines_and_extra_keys()
    {
        var font = Parse("somefuture line k=1\n" + MinimalFont.Replace("unicode=1", "unicode=1 futurekey=7"));

        Assert.Equal(23, font.LineHeight);
        Assert.True(font.TryGetGlyph('A', out _));
    }

    [Fact]
    public void Parse_reads_kerning_pairs_and_reports_missing_pairs_as_zero()
    {
        var font = Parse(MinimalFont + "\nkernings count=1\nkerning first=65 second=103 amount=-1\n");

        Assert.Equal(-1, font.Kerning('A', 'g'));
        Assert.Equal(0, font.Kerning('g', 'A'));
    }

    [Fact]
    public void Parse_names_the_line_of_a_malformed_value()
    {
        var broken = MinimalFont.Replace("xadvance=12", "xadvance=fast");

        var ex = Assert.Throws<FormatException>(() => Parse(broken));
        Assert.Contains("5", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Layout_places_glyphs_by_pen_advance_on_one_line()
    {
        var layout = BmFontText.Layout(Parse(MinimalFont), "Ag");

        Assert.Equal(2, layout.Glyphs.Count);
        Assert.Equal(('A', 0, 5), (layout.Glyphs[0].Character, layout.Glyphs[0].X, layout.Glyphs[0].Y));
        Assert.Equal(('g', 13, 8), (layout.Glyphs[1].Character, layout.Glyphs[1].X, layout.Glyphs[1].Y));
        Assert.Equal(23, layout.Width);
        Assert.Equal(23, layout.Height);
    }

    [Fact]
    public void Layout_applies_kerning_between_neighbors()
    {
        var font = Parse(MinimalFont + "\nkernings count=1\nkerning first=65 second=103 amount=-2\n");

        var layout = BmFontText.Layout(font, "Ag");

        Assert.Equal(11, layout.Glyphs[1].X);
        Assert.Equal(21, layout.Width);
    }

    [Fact]
    public void Layout_starts_a_new_line_on_newline()
    {
        var layout = BmFontText.Layout(Parse(MinimalFont), "A\nA");

        Assert.Equal(2, layout.Glyphs.Count);
        Assert.Equal(0, layout.Glyphs[1].X);
        Assert.Equal(23 + 5, layout.Glyphs[1].Y);
    }

    [Fact]
    public void Layout_wraps_words_at_the_wrap_width()
    {
        var layout = BmFontText.Layout(Parse(MinimalFont), "Ag Ag", 25);

        Assert.Equal(2, layout.Glyphs.Count(c => c.Character == 'A'));
        Assert.Equal(2, layout.Glyphs.Count(g => g.Y < 23));
        Assert.Equal(2, layout.Glyphs.Count(g => g.Y >= 23));
        Assert.True(layout.Width <= 25);
    }

    [Fact]
    public void Layout_skips_glyphs_the_font_does_not_have()
    {
        var layout = BmFontText.Layout(Parse(MinimalFont), "Aé");

        Assert.Single(layout.Glyphs);
        Assert.Equal('A', layout.Glyphs[0].Character);
    }

    [Fact]
    public void The_committed_font_covers_every_character_the_sample_strings_use()
    {
        var fontPath = FindCommittedFont();
        using var reader = new StreamReader(fontPath);
        var font = BmFont.Parse(reader);

        var used = string.Concat(SampleHud.DialogLines)
            + string.Concat(Enum.GetValues<StoryScene>().Select(SampleHud.Caption));
        var missing = used.Distinct().Where(c => !font.TryGetGlyph(c, out _)).ToList();

        Assert.True(missing.Count == 0,
            $"hud.fnt is missing glyphs for: {string.Join(" ", missing.Select(c => $"U+{((int)c).ToString("X4", CultureInfo.InvariantCulture)}"))}");
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(fontPath)!, font.PageFile)),
            $"the atlas page '{font.PageFile}' is missing next to hud.fnt");
    }

    [Fact]
    public void The_dialog_lines_match_the_story_controller_line_count()
    {
        Assert.Equal(StoryController.DialogLineCount, SampleHud.DialogLines.Length);
    }

    private static string FindCommittedFont()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "samples", "story", "Duack.Sample.Story.Desktop", "Content", "Fonts", "hud.fnt");
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("hud.fnt not found under a samples/story/Duack.Sample.Story.Desktop/Content/Fonts directory above the test output");
    }
}
