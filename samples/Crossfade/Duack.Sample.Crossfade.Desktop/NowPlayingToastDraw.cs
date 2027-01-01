namespace Duack.Sample.Crossfade;

using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

/// <summary>
/// Draws the now-playing toast: the engine-free <see cref="NowPlayingToast"/> model says
/// whether, what, and how opaque; this class draws it in the bottom-left corner as a dark
/// panel with the text as quads from the committed BMFont atlas (no content pipeline, no
/// SpriteFont - the story heads' HUD route; the crossfade sample has no canvas text path
/// of its own). This file is byte-identical in all three heads (Desktop, KNI, Web): the
/// heads cannot share a project (per-sample ownership over shared abstractions), so the
/// copies are kept identical and pinned by hash (NowPlayingToastDrawTests).
/// </summary>
public sealed class NowPlayingToastDraw
{
    private const string FontUri = "Content/Fonts/hud.fnt";

    // The settings pill's palette (the dark panel, the green text), so the toast reads
    // as this sample's toast, not a new surface.
    private static readonly Color PanelColor = new(30, 41, 59);
    private static readonly Color TextColor = new(74, 222, 128);

    private readonly SpriteBatch _spriteBatch;
    private readonly Texture2D _pixel;
    private readonly Texture2D _atlas;
    private readonly BmFont _font;

    public NowPlayingToastDraw(GraphicsDevice device)
    {
        _spriteBatch = new SpriteBatch(device);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });

        using var stream = TitleContainer.OpenStream(FontUri);
        using var reader = new StreamReader(stream);
        _font = BmFont.Parse(reader);
        using var atlasStream = TitleContainer.OpenStream("Content/Fonts/" + _font.PageFile);
        _atlas = Texture2D.FromStream(device, atlasStream);
    }

    /// <summary>Draws the toast into the viewport's bottom-left corner while the model is
    /// visible; a hidden toast draws nothing at all - the toast is event feedback, the
    /// fade rides the model's alpha.</summary>
    public void Draw(NowPlayingToast toast, int viewportWidth, int viewportHeight)
    {
        if (!toast.Visible)
            return;

        var layout = BmFontText.Layout(_font, toast.Text);
        var panel = new Rectangle(
            NowPlayingToast.MarginX,
            viewportHeight - NowPlayingToast.MarginBottom - layout.Height - NowPlayingToast.PaddingY * 2,
            layout.Width + NowPlayingToast.PaddingX * 2,
            layout.Height + NowPlayingToast.PaddingY * 2);

        _spriteBatch.Begin();
        _spriteBatch.Draw(_pixel, panel, PanelColor * toast.Alpha);
        foreach (var placement in layout.Glyphs)
        {
            if (placement.Glyph.Width < 1 || placement.Glyph.Height < 1)
                continue;
            var destination = new Rectangle(
                panel.X + NowPlayingToast.PaddingX + placement.X,
                panel.Y + NowPlayingToast.PaddingY + placement.Y,
                placement.Glyph.Width, placement.Glyph.Height);
            var source = new Rectangle(
                placement.Glyph.X, placement.Glyph.Y, placement.Glyph.Width, placement.Glyph.Height);
            _spriteBatch.Draw(_atlas, destination, source, TextColor * toast.Alpha);
        }
        _spriteBatch.End();
    }
}
