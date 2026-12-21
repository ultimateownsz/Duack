using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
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
    // the first draw never blocks on the network.
    private static readonly Dictionary<string, byte[]> Prefetched = new();

    /// <summary>Fetches every candidate of the sample's assets (plus the font's atlas page
    /// and two deliberate probes: a missing texture for the named-miss report, and an
    /// animation that only exists as .achx for the candidate-order fallback). Awaits
    /// completion; call before the first draw frame.</summary>
    public static async Task PrefetchAsync(HttpClient http)
    {
        await Prefetch(http, RawAssetKind.Font, "hud");
        await Prefetch(http, RawAssetKind.Texture, "missing");
        await Prefetch(http, RawAssetKind.Animation, "hero");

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
        if (Prefetched.ContainsKey(uri))
            return;

        try
        {
            Prefetched[uri] = await http.GetByteArrayAsync(uri);
            Console.WriteLine($"[exp14] fetched {uri} ({Prefetched[uri].Length} bytes)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[exp14] miss {uri} - {ex.GetType().Name}");
        }
    }

    /// <summary>Opens a URI from the warm prefetch cache, falling back to KNI's
    /// <c>TitleContainer</c> (sync) when the prefetch has not run or missed it.</summary>
    private static Stream? TryOpen(string uri)
    {
        if (Prefetched.TryGetValue(uri, out var bytes))
            return new MemoryStream(bytes);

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

    /// <summary>Loads a texture by name (<c>Content/Textures/{name}.png</c>) and decodes it.
    /// Sprites take this route when they land.</summary>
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
