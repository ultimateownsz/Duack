using System.IO;
using Duack.Sample.Story;

namespace Duack.Sample.Story.Tests;

/// <summary>
/// Pins the raw-asset contract headlessly: the per-kind candidate order, the first-openable
/// load with its named miss, and the atlas page resolution the font loader inherits. No
/// graphics device, no engine package — the opener is a fake dictionary.
/// </summary>
public class RawAssetsTests
{
    private static RawAssetLoader Loader(IReadOnlyDictionary<string, string> files) =>
        new(uri => files.TryGetValue(uri, out var text) ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)) : null);

    [Fact]
    public void Candidates_compose_the_per_kind_extension_order()
    {
        Assert.Equal(new[] { "Content/Textures/sprite.png" },
            RawAssets.Candidates(RawAssetKind.Texture, "sprite"));
        Assert.Equal(new[] { "Content/Fonts/hud.fnt" },
            RawAssets.Candidates(RawAssetKind.Font, "hud"));
        Assert.Equal(new[] { "Content/Animations/hero.achj", "Content/Animations/hero.achx" },
            RawAssets.Candidates(RawAssetKind.Animation, "hero"));
    }

    [Fact]
    public void Candidates_honour_a_custom_root()
    {
        Assert.Equal(new[] { "Assets/Fonts/hud.fnt" },
            RawAssets.Candidates(RawAssetKind.Font, "hud", "Assets"));
    }

    [Fact]
    public void Load_returns_the_first_openable_candidate_and_its_uri()
    {
        var loader = Loader(new Dictionary<string, string>
        {
            ["Content/Animations/hero.achj"] = "clip",
        });

        var (stream, uri) = loader.Load(RawAssetKind.Animation, "hero");

        Assert.Equal("Content/Animations/hero.achj", uri);
        using var reader = new StreamReader(stream);
        Assert.Equal("clip", reader.ReadToEnd());
    }

    [Fact]
    public void TryLoad_reports_every_attempted_candidate_on_a_miss()
    {
        var loader = Loader(new Dictionary<string, string>());

        var loaded = loader.TryLoad(RawAssetKind.Texture, "sprite",
            out var stream, out var uri, out var attempted);

        Assert.False(loaded);
        Assert.Null(stream);
        Assert.Null(uri);
        Assert.Equal(new[] { "Content/Textures/sprite.png" }, attempted);
    }

    [Fact]
    public void Animation_falls_through_achj_to_achx_and_reports_both_on_a_miss()
    {
        var loader = Loader(new Dictionary<string, string>
        {
            ["Content/Animations/hero.achx"] = "chains",
        });

        var (stream, uri) = loader.Load(RawAssetKind.Animation, "hero");
        using (stream)
        using (var reader = new StreamReader(stream))
            Assert.Equal("Content/Animations/hero.achx", uri);

        var missing = Loader(new Dictionary<string, string>());
        Assert.False(missing.TryLoad(RawAssetKind.Animation, "hero",
            out _, out _, out var attempted));
        Assert.Equal(new[] { "Content/Animations/hero.achj", "Content/Animations/hero.achx" },
            attempted);
    }

    [Fact]
    public void Load_names_every_attempted_path_on_a_miss()
    {
        var loader = Loader(new Dictionary<string, string>());

        var miss = Assert.Throws<RawAssetNotFoundException>(
            () => loader.Load(RawAssetKind.Font, "hud"));

        Assert.Equal(RawAssetKind.Font, miss.Kind);
        Assert.Equal("hud", miss.Name);
        Assert.Equal(new[] { "Content/Fonts/hud.fnt" }, miss.Attempted);
        Assert.Contains("Content/Fonts/hud.fnt", miss.Message);
    }

    [Fact]
    public void LoadUri_opens_the_named_uri_and_names_it_on_a_miss()
    {
        var loader = Loader(new Dictionary<string, string>
        {
            ["Content/Fonts/hud.png"] = "atlas",
        });

        using (var stream = loader.LoadUri("Content/Fonts/hud.png"))
        using (var reader = new StreamReader(stream))
            Assert.Equal("atlas", reader.ReadToEnd());

        var miss = Assert.Throws<RawAssetNotFoundException>(() => loader.LoadUri("Content/Fonts/missing.png"));
        Assert.Equal(new[] { "Content/Fonts/missing.png" }, miss.Attempted);
        Assert.Contains("Content/Fonts/missing.png", miss.Message);
    }

    [Fact]
    public void FontAtlasPage_resolves_next_to_the_fnt()
    {
        var font = Parse("page id=0 file=\"hud.png\"");

        Assert.Equal("Content/Fonts/hud.png",
            RawAssets.FontAtlasPage("Content/Fonts/hud.fnt", font));
        Assert.Equal("hud.png", RawAssets.FontAtlasPage("hud.fnt", font));
    }

    [Fact]
    public void FontAtlasPage_keeps_the_uri_forward_slash_canonical()
    {
        // Path.GetDirectoryName normalizes to backslashes on Windows, which leaked a
        // mixed-separator URI (#314): the atlas URI is contractually forward-slash on every
        // platform (Candidates builds them that way; case-sensitive web hosts 404 on a
        // mismatch), so a Windows-style input must normalize to it too.
        var font = Parse("page id=0 file=\"hud.png\"");

        Assert.Equal("Content/Fonts/hud.png",
            RawAssets.FontAtlasPage("Content\\Fonts\\hud.fnt", font));
    }

    [Fact]
    public void Load_rejects_an_empty_name_and_a_null_opener()
    {
        var loader = Loader(new Dictionary<string, string>());

        Assert.Throws<ArgumentException>(() => loader.Load(RawAssetKind.Texture, ""));
        Assert.Throws<ArgumentNullException>(() => new RawAssetLoader(null!));
    }

    [Fact]
    public void The_committed_font_loads_through_the_contract_with_its_atlas_page()
    {
        var root = FindStoryContentRoot();
        var loader = new RawAssetLoader(uri =>
        {
            var path = Path.Combine(root, uri);
            return File.Exists(path) ? File.OpenRead(path) : null;
        });

        var (stream, uri) = loader.Load(RawAssetKind.Font, "hud");
        BmFont font;
        using (stream)
        using (var reader = new StreamReader(stream))
            font = BmFont.Parse(reader);

        var atlasUri = RawAssets.FontAtlasPage(uri, font);
        using var atlas = loader.LoadUri(atlasUri);

        Assert.Equal("Content/Fonts/hud.fnt", uri);
        Assert.Equal("Content/Fonts/" + font.PageFile, atlasUri);
        Assert.True(atlas.Length > 0, "the committed atlas page is empty");
    }

    private static string FindStoryContentRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "samples", "Story", "Duack.Sample.Story.Desktop");
            if (Directory.Exists(candidate))
                return candidate;
            dir = dir.Parent!;
        }

        throw new DirectoryNotFoundException("samples/Story/Duack.Sample.Story.Desktop not found above the test output");
    }

    private static BmFont Parse(string pageLine)
    {
        var fnt = string.Join('\n',
            "info face=test size=18 bold=0 italic=0 unicode=1",
            "common lineHeight=23 base=18 scaleW=128 scaleH=64 pages=1 packed=0",
            pageLine,
            "chars count=1",
            "char id=65 x=0 y=0 width=12 height=13 xoffset=0 yoffset=5 xadvance=12 page=0 chnl=15");
        using var reader = new StringReader(fnt);
        return BmFont.Parse(reader);
    }
}
