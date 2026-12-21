using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Duack.Sample.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Duack.Sample.Story.Web;

/// <summary>
/// The web head's raw-asset adapter: the only place this sample touches
/// <see cref="Texture2D.FromStream"/>. Candidate order and miss reporting come from the
/// shared engine-free contract (<see cref="RawAssetLoader"/>); this file owns the
/// engine-typed decode.
/// </summary>
internal static class RawAssetAdapters
{
    // exp 14 (the branch is evidence, never merged as-is): the adapter prefetches the
    // sample's raw assets over async HTTP before the game loop starts and serves the
    // sync contract from the warm cache, so no async member leaks into the contract and
    // the first draw never blocks on the network. Known misses are cached too, so a
    // deliberately missing candidate never re-probes through KNI's sync XHR.
    private static readonly Dictionary<string, byte[]> Prefetched = new();
    private static readonly HashSet<string> Missed = new();

    internal sealed record AchxFrame(
        string TextureName, float FrameLength, int Left, int Top, int Right, int Bottom);

    /// <summary>Fetches every candidate of the sample's assets (plus the font's atlas
    /// page and two deliberate probes: a missing texture for the named-miss report, and
    /// an animation that only exists as .achx for the candidate-order fallback), then
    /// the textures the parsed animation names. Awaits completion; call before the first
    /// draw frame.</summary>
    public static async Task PrefetchAsync(HttpClient http)
    {
        await Prefetch(http, RawAssetKind.Font, "hud");
        await Prefetch(http, RawAssetKind.Texture, "missing");
        await Prefetch(http, RawAssetKind.Animation, "hero");

        var achxUri = RawAssets.Candidates(RawAssetKind.Animation, "hero")
            .FirstOrDefault(u => Prefetched.ContainsKey(u));
        if (achxUri is not null)
            foreach (var texture in ParseAchx(new MemoryStream(Prefetched[achxUri])).Select(f => f.TextureName).Distinct())
                await Fetch(http, NextTo(achxUri, texture));

        Console.WriteLine("[exp14] prefetch complete: "
            + $"{Prefetched.Count} fetched, all before the first draw frame");
    }

    private static async Task Prefetch(HttpClient http, RawAssetKind kind, string name)
    {
        var candidates = RawAssets.Candidates(kind, name);
        foreach (var uri in candidates)
            await Fetch(http, uri);

        if (kind == RawAssetKind.Font)
        {
            var fntUri = candidates.FirstOrDefault(u => Prefetched.ContainsKey(u));
            if (fntUri is not null)
            {
                using var reader = new StreamReader(new MemoryStream(Prefetched[fntUri]), Encoding.UTF8);
                var font = BmFont.Parse(reader);
                await Fetch(http, RawAssets.FontAtlasPage(fntUri, font));
            }
        }
    }

    private static async Task Fetch(HttpClient http, string uri)
    {
        if (Prefetched.ContainsKey(uri) || Missed.Contains(uri))
            return;

        try
        {
            Prefetched[uri] = await http.GetByteArrayAsync(uri);
            Console.WriteLine($"[exp14] fetched {uri} ({Prefetched[uri].Length} bytes)");
        }
        catch (Exception ex)
        {
            Missed.Add(uri);
            Console.WriteLine($"[exp14] miss {uri} - {ex.GetType().Name}");
        }
    }

    private static string NextTo(string fileUri, string fileName) =>
        fileUri.Contains('/') ? fileUri[..(fileUri.LastIndexOf('/') + 1)] + fileName : fileName;

    /// <summary>Parses the AnimationEditor .achx chain shape the sample's hero uses:
    /// frames with a texture name relative to the .achx, a length in seconds, and
    /// pixel coordinates. Spike-scoped - a real decoder belongs to the sample-quality
    /// redesign if the verdict adopts.</summary>
    internal static List<AchxFrame> ParseAchx(Stream stream)
    {
        var root = XDocument.Load(stream).Root ?? throw new InvalidDataException("empty achx");
        var chain = root.Element("AnimationChain")
            ?? throw new InvalidDataException("no AnimationChain in achx");
        return chain.Elements("Frame").Select(e => new AchxFrame(
            (string?)e.Element("TextureName") ?? "",
            (float?)e.Element("FrameLength") ?? 0.5f,
            (int?)e.Element("LeftCoordinate") ?? 0,
            (int?)e.Element("TopCoordinate") ?? 0,
            (int?)e.Element("RightCoordinate") ?? 0,
            (int?)e.Element("BottomCoordinate") ?? 0)).ToList();
    }

    /// <summary>Opens a URI from the warm prefetch cache; known misses are negative-
    /// cached so they never fall through to the sync fetch, and anything unprobed falls
    /// back to KNI's <c>TitleContainer</c>.</summary>
    private static Stream? TryOpen(string uri)
    {
        if (Prefetched.TryGetValue(uri, out var bytes))
            return new MemoryStream(bytes);
        if (Missed.Contains(uri))
            return null;

        try
        {
            return TitleContainer.OpenStream(uri);
        }
        catch
        {
            return null;
        }
    }

    private static RawAssetLoader Loader => new(TryOpen);

    /// <summary>Loads the hero animation through the contract and decodes the texture
    /// its frames name (resolved next to the .achx): the walking sprite the player
    /// rectangle is replaced with, so the loading is visible on screen.</summary>
    public static (List<AchxFrame> Frames, Texture2D Texture)? HeroSprite(GraphicsDevice graphicsDevice)
    {
        var (stream, uri) = Loader.Load(RawAssetKind.Animation, "hero");
        using (stream)
        {
            var frames = ParseAchx(stream);
            var textureName = frames.FirstOrDefault()?.TextureName;
            if (string.IsNullOrEmpty(textureName))
                return null;

            using var textureStream = Loader.LoadUri(NextTo(uri, textureName));
            Console.WriteLine($"[exp14] hero sprite: {frames.Count} frames, texture {NextTo(uri, textureName)}");
            return (frames, Texture2D.FromStream(graphicsDevice, textureStream));
        }
    }

    /// <summary>Loads a texture by name (<c>Content/Textures/{name}.png</c>) and decodes it.</summary>
    public static Texture2D Texture(GraphicsDevice graphicsDevice, string name)
    {
        using var stream = Loader.Load(RawAssetKind.Texture, name).Stream;
        return Texture2D.FromStream(graphicsDevice, stream);
    }

    /// <summary>Loads a BMFont and its atlas page: the <c>.fnt</c> through the contract's font
    /// candidates, then the page the parsed font names, resolved next to the <c>.fnt</c>
    /// — the decode stays here, the path follows the font's own data.</summary>
    public static (BmFont Font, Texture2D Atlas) Font(GraphicsDevice graphicsDevice, string name)
    {
        var (stream, uri) = Loader.Load(RawAssetKind.Font, name);
        using (stream)
        using (var reader = new StreamReader(stream))
        {
            var font = BmFont.Parse(reader);
            using var atlasStream = Loader.LoadUri(RawAssets.FontAtlasPage(uri, font));
            return (font, Texture2D.FromStream(graphicsDevice, atlasStream));
        }
    }

    /// <summary>Exercises the two report paths the experiment's criteria name: a deliberately
    /// missing texture (the named miss listing every attempted candidate) and an animation
    /// that exists only as .achx (the candidate-order fallback). Logs both; throws nothing.</summary>
    internal static void LogContractReports()
    {
        if (!Loader.TryLoad(RawAssetKind.Texture, "missing", out _, out _, out var attempted))
            Console.WriteLine($"[exp14] named miss: {string.Join(", ", attempted)}");

        var (stream, uri) = Loader.Load(RawAssetKind.Animation, "hero");
        using (stream)
            Console.WriteLine($"[exp14] fallback resolved via candidate order: {uri}");
    }
}
