using System.IO;
using Duack.Sample.Dungeon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Duack.Sample.Dungeon;

/// <summary>
/// The web head's raw-asset adapter: the only place this sample touches
/// <see cref="Texture2D.FromStream"/>. Candidate order and miss reporting come from the
/// shared engine-free contract (<see cref="RawAssetLoader"/>); this file owns the
/// engine-typed decode (the MonoGame.Web runtime stages the file behind
/// <c>TitleContainer</c> from the publish output before the managed app starts).
/// </summary>
internal static class RawAssetAdapters
{
    /// <summary>Opens a URI through KNI's <c>TitleContainer</c>, or null on a miss.</summary>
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
}
