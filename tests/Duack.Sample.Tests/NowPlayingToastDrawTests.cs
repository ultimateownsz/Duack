using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Duack.Sample.Crossfade;

namespace Duack.Sample.Tests;

/// <summary>
/// Pins the now-playing toast's draw side at the source level (a headless run cannot
/// exercise a GPU): the three heads' <c>NowPlayingToastDraw.cs</c> must stay byte-identical
/// - the heads cannot share a project, so the copies are the draw and the hash is the
/// parity proof - and the committed atlas must cover every character the toast can show.
/// The rendering itself stays head-side presentation over the pinned model, unpinned.
/// </summary>
public class NowPlayingToastDrawTests
{
    [Fact]
    public void The_three_heads_toast_draw_is_byte_identical()
    {
        var desktop = ReadHeadCopy("Duack.Sample.Crossfade.Desktop");
        var kni = ReadHeadCopy("Duack.Sample.Crossfade.KNI");
        var web = ReadHeadCopy("Duack.Sample.Crossfade.Web");

        Assert.True(desktop == kni,
            $"the KNI head's NowPlayingToastDraw.cs drifted from the Desktop head's " +
            $"(sha256 {Hash(desktop)} vs {Hash(kni)})");
        Assert.True(desktop == web,
            $"the Web head's NowPlayingToastDraw.cs drifted from the Desktop head's " +
            $"(sha256 {Hash(web)} vs {Hash(desktop)})");
    }

    [Fact]
    public void The_committed_atlas_covers_every_character_the_toast_shows()
    {
        BmFont font;
        using (var reader = new StreamReader(FindCommittedFont()))
            font = BmFont.Parse(reader);

        var manifest = AudioLibraryManifestJson.Deserialize(File.ReadAllText(FindCommittedManifest()));
        var used = "Now playing: " + string.Join("", manifest.Tracks);
        var missing = used.Distinct().Where(c => !font.TryGetGlyph(c, out _)).ToList();

        Assert.True(missing.Count == 0,
            $"hud.fnt is missing glyphs for: {string.Join(" ", missing.Select(c => $"U+{((int)c).ToString("X4", CultureInfo.InvariantCulture)}"))}");
    }

    private static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static string ReadHeadCopy(string headProject)
    {
        var path = FindAbove(Path.Combine("samples", "Crossfade", headProject, "NowPlayingToastDraw.cs"));
        return File.ReadAllText(path);
    }

    private static string FindCommittedFont() =>
        FindAbove(Path.Combine("samples", "Crossfade", "Duack.Sample.Crossfade", "Content", "Fonts", "hud.fnt"));

    private static string FindCommittedManifest() =>
        FindAbove(Path.Combine("samples", "Crossfade", "Duack.Sample.Crossfade", "Content", "Audio", "audio-manifest.json"));

    private static string FindAbove(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, relativePath);
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }

        throw new FileNotFoundException($"{relativePath} not found above the test output");
    }
}
