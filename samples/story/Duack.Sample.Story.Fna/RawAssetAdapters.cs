using System.IO;
using System.Xml.Linq;
using Duack.Sample.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Duack.Sample.Story.Fna;

/// <summary>
/// The FNA head's raw-asset adapter: the only place this sample touches
/// <see cref="Texture2D.FromStream"/>. Candidate order and miss reporting come from the
/// shared engine-free contract (<see cref="RawAssetLoader"/>); this file owns the
/// engine-typed decode. Identical in shape to the MonoGame and KNI adapters - the
/// experiment's claim is that a new head is an adapter, not a rework.
/// </summary>
internal static class RawAssetAdapters
{
    internal sealed record AchxFrame(
        string TextureName, float FrameLength, int Left, int Top, int Right, int Bottom);

    /// <summary>Opens a URI through FNA's <c>TitleContainer</c>, or null on a miss.</summary>
    private static Stream? TryOpen(string uri)
    {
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

    /// <summary>Loads a texture by name (<c>Content/Textures/{name}.png</c>) and decodes it.</summary>
    public static Texture2D Texture(GraphicsDevice graphicsDevice, string name)
    {
        using var stream = Loader.Load(RawAssetKind.Texture, name).Stream;
        return Texture2D.FromStream(graphicsDevice, stream);
    }

    /// <summary>Loads a BMFont and its atlas page: the <c>.fnt</c> through the contract's font
    /// candidates, then the page the parsed font names, resolved next to the <c>.fnt</c>.</summary>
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

    /// <summary>Loads the hero animation through the contract's Animation candidates
    /// (.achj first, .achx second) and decodes the texture its frames name, resolved next
    /// to the animation file - the same authored-data rule as the font's atlas page.</summary>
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
            return (frames, Texture2D.FromStream(graphicsDevice, textureStream));
        }
    }

    /// <summary>Parses the AnimationEditor .achx chain shape the hero uses: frames with a
    /// texture name relative to the .achx, a length in seconds, pixel coordinates. Spike-
    /// scoped duplication of the web head's parser - whether it extracts into the sample
    /// core is a shipping decision, not the experiment's.</summary>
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

    private static string NextTo(string fileUri, string fileName) =>
        fileUri.Contains('/') ? fileUri[..(fileUri.LastIndexOf('/') + 1)] + fileName : fileName;
}
