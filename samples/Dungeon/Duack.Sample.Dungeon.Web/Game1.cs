using System;
using System.Collections.Generic;
using Duack.Sample.Dungeon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Platform.Input;

namespace Duack.Sample.Dungeon.Web;

/// <summary>
/// KNI/BlazorGL web counterpart of the dungeon head: the same engine-free
/// <see cref="DungeonSetup"/> — walk + dash over chasers, with the camera rig
/// (lookahead, lerp, shake), hit-stop, squash &amp; stretch, and particles doing the
/// game-feel work (#286); points, upgrade menus, and runs riding the survivors loop (#293).
/// The game runs silent by design: the audio layer is a later phase.
///
/// <para>Keyboard: WASD or arrows move, the mouse aims the gun, left-click/Space/J fires,
/// LeftShift/K dashes, 1/2/3 pick upgrades, Enter starts the next run, Esc quits. Gamepad:
/// left stick or D-pad moves, right stick aims, A/right-trigger fires, B/left-trigger
/// dashes, A/B/X pick upgrades, Start starts the next run.</para>
/// </summary>
public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;
    private BmFont _hudFont = null!;
    private Texture2D _hudFontAtlas = null!;
    private const float HudTextScale = 0.8f; // relative to the 20px BMFont's native size

    private readonly DungeonSetup _dungeon = new();
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _clock;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        
        // HUD text: the committed BMFont atlas (no content pipeline, no SpriteFont), loaded
        // through the shared raw-asset contract — the only FromStream lives in the adapter.
        (_hudFont, _hudFontAtlas) = RawAssetAdapters.Font(GraphicsDevice, "hud");
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += dt;

        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape))
            Exit();
        var pad = GamePad.GetState(PlayerIndex.One);

        switch (_dungeon.Phase)
        {
            case DungeonPhase.UpgradeChoice:
                // The menu holds the world; the choice keys are explicit presses (#293).
                _dungeon.Update(dt, default);
                TryChooseUpgrade(keyboard, pad);
                break;
            case DungeonPhase.RunOver:
                _dungeon.Update(dt, default);
                if (KeyPressed(keyboard, Keys.Enter, Keys.Space) || PadPressed(pad, Buttons.Start))
                    _dungeon.StartRun();
                break;
            default:
                _dungeon.Update(dt, ReadInput(keyboard, pad, Mouse.GetState()));
                break;
        }

        _previousKeyboard = keyboard;
        _previousPad = pad;
        base.Update(gameTime);
    }

    private void TryChooseUpgrade(KeyboardState keyboard, GamePadState pad)
    {
        if (KeyPressed(keyboard, Keys.D1, Keys.NumPad1) || PadPressed(pad, Buttons.A))
            _dungeon.ChooseUpgrade(0);
        else if (KeyPressed(keyboard, Keys.D2, Keys.NumPad2) || PadPressed(pad, Buttons.B))
            _dungeon.ChooseUpgrade(1);
        else if (KeyPressed(keyboard, Keys.D3, Keys.NumPad3) || PadPressed(pad, Buttons.X))
            _dungeon.ChooseUpgrade(2);
    }

    private bool KeyPressed(KeyboardState keyboard, params Keys[] keys)
    {
        foreach (var key in keys)
            if (keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key))
                return true;
        return false;
    }

    private bool PadPressed(GamePadState pad, Buttons button) =>
        pad.IsConnected && _previousPad.IsConnected &&
        pad.IsButtonDown(button) && !_previousPad.IsButtonDown(button);

    /// <summary>
    /// Keyboard, mouse, and gamepad land on the same <see cref="DungeonInput"/>: WASD/arrows
    /// or left-stick/D-pad move; the mouse cursor (world space, via the last Draw pass's
    /// transform) or the right stick aims the gun; fire is a hold, the dash fires on the
    /// press, not the hold (the core's cooldown would otherwise re-fire on every held frame).
    /// </summary>
    private DungeonInput ReadInput(KeyboardState keyboard, GamePadState pad, MouseState mouse)
    {
        var moveX = 0f;
        var moveY = 0f;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) moveX -= 1f;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) moveX += 1f;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up)) moveY -= 1f;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down)) moveY += 1f;

        if (pad.IsConnected)
        {
            var stickX = pad.ThumbSticks.Left.X;
            var stickY = pad.ThumbSticks.Left.Y;
            if (MathF.Abs(stickX) > 0.25f || MathF.Abs(stickY) > 0.25f)
            {
                moveX += stickX;
                moveY -= stickY;
            }
            if (pad.DPad.Left == ButtonState.Pressed) moveX -= 1f;
            if (pad.DPad.Right == ButtonState.Pressed) moveX += 1f;
            if (pad.DPad.Up == ButtonState.Pressed) moveY -= 1f;
            if (pad.DPad.Down == ButtonState.Pressed) moveY += 1f;
        }

        // The gun aims where the cursor points, in world space: one frame stale (the
        // transform comes from the last Draw), which no player can feel.
        var aimX = 0f;
        var aimY = 0f;
        var cursorX = _viewLeftX + (mouse.X - _originX) / _viewScale;
        var cursorY = _viewTopY + (mouse.Y - _originY) / _viewScale;
        var aimDx = cursorX - _dungeon.PlayerX;
        var aimDy = cursorY - _dungeon.PlayerY;
        var aimLength = MathF.Sqrt(aimDx * aimDx + aimDy * aimDy);
        if (aimLength > 2f)
        {
            aimX = aimDx / aimLength;
            aimY = aimDy / aimLength;
        }

        if (pad.IsConnected)
        {
            var stickX = pad.ThumbSticks.Right.X;
            var stickY = pad.ThumbSticks.Right.Y;
            if (MathF.Abs(stickX) > 0.3f || MathF.Abs(stickY) > 0.3f)
            {
                aimX = stickX;
                aimY = -stickY;
            }
        }

        var shoot = mouse.LeftButton == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Space) ||
                    keyboard.IsKeyDown(Keys.J) ||
                    (pad.IsConnected && (pad.Buttons.A == ButtonState.Pressed || pad.Triggers.Right > 0.5f));
        var dashHeld = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.K) ||
                       (pad.IsConnected && (pad.Buttons.B == ButtonState.Pressed || pad.Triggers.Left > 0.5f));
        var dashHeldBefore = _previousKeyboard.IsKeyDown(Keys.LeftShift) || _previousKeyboard.IsKeyDown(Keys.K) ||
                             (_previousPad.IsConnected && (_previousPad.Buttons.B == ButtonState.Pressed ||
                                                           _previousPad.Triggers.Left > 0.5f));

        return new DungeonInput(Math.Clamp(moveX, -1f, 1f), Math.Clamp(moveY, -1f, 1f), aimX, aimY, shoot, dashHeld && !dashHeldBefore);
    }

    protected override void Draw(GameTime gameTime)
    {
        var viewport = GraphicsDevice.Viewport;
        GraphicsDevice.Clear(new Color(18, 15, 24));

        _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);

        // The camera's 640x360 view of the 1280x720 world, uniformly scaled and letterboxed
        // into the viewport; the shake offset rides the view origin.
        var scale = MathF.Min(viewport.Width / DungeonTuning.CameraViewWidth, viewport.Height / DungeonTuning.CameraViewHeight);
        _viewLeftX = _dungeon.CameraX - DungeonTuning.CameraViewWidth / 2f + _dungeon.ShakeX;
        _viewTopY = _dungeon.CameraY - DungeonTuning.CameraViewHeight / 2f + _dungeon.ShakeY;
        _viewScale = scale;
        _originX = (viewport.Width - DungeonTuning.CameraViewWidth * scale) / 2f;
        _originY = (viewport.Height - DungeonTuning.CameraViewHeight * scale) / 2f;
        var originX = (int)_originX;
        var originY = (int)_originY;

        // The world floor, so the camera travel and shake are visible against the bounds.
        DrawWorldRect(originX, originY, scale, DungeonTuning.WorldWidth / 2f, DungeonTuning.WorldHeight / 2f,
            DungeonTuning.WorldWidth, DungeonTuning.WorldHeight, new Color(30, 25, 38));

        foreach (var particle in _dungeon.Particles)
            DrawWorldRect(originX, originY, scale, particle.X, particle.Y, particle.Size, particle.Size,
                Color.Gold * particle.Life01);

        foreach (var bullet in _dungeon.Bullets)
            DrawWorldRect(originX, originY, scale, bullet.X, bullet.Y, 8f, 8f, Color.Yellow);

        foreach (var enemy in _dungeon.Enemies)
            DrawWorldRect(originX, originY, scale, enemy.X, enemy.Y, DungeonTuning.EnemyRadius * 2f, DungeonTuning.EnemyRadius * 2f, Color.OrangeRed);

        // The gun: a short barrel pointing where the core's aim points.
        var gunX = _dungeon.PlayerX + _dungeon.AimX * (DungeonTuning.PlayerHalf + 6f);
        var gunY = _dungeon.PlayerY + _dungeon.AimY * (DungeonTuning.PlayerHalf + 6f);
        DrawWorldRect(originX, originY, scale, gunX, gunY, 14f, 5f, Color.LightSteelBlue);

        // The player, squashed and stretched by the core's pose; it flickers while
        // invulnerable so the i-frame window reads on screen.
        if (!(_dungeon.PlayerInvulnerable && (int)(_clock * 10f) % 2 == 0))
            DrawWorldRectScaled(originX, originY, scale, _dungeon.PlayerX, _dungeon.PlayerY,
                DungeonTuning.PlayerHalf * 2f, DungeonTuning.PlayerHalf * 2f,
                _dungeon.PlayerScaleX, _dungeon.PlayerScaleY, Color.CornflowerBlue);

        DrawHud(originX, originY, scale);
        if (_dungeon.Phase == DungeonPhase.UpgradeChoice)
            DrawUpgradeMenu(originX, originY, scale);
        if (_dungeon.Phase == DungeonPhase.RunOver)
            DrawRunOver(originX, originY, scale);

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawWorldRect(int originX, int originY, float scale, float worldX, float worldY, float w, float h, Color color)
    {
        var left = originX + (worldX - w / 2f - _viewLeftX) * scale;
        var top = originY + (worldY - h / 2f - _viewTopY) * scale;
        DrawRect(new Rectangle((int)left, (int)top, Math.Max(1, (int)(w * scale)), Math.Max(1, (int)(h * scale))), color);
    }

    private void DrawWorldRectScaled(int originX, int originY, float scale, float worldX, float worldY, float w, float h, float scaleX, float scaleY, Color color)
    {
        // The pose scales the body around its center.
        var left = originX + (worldX - w / 2f - _viewLeftX) * scale - w * scale * (scaleX - 1f) / 2f;
        var top = originY + (worldY - h / 2f - _viewTopY) * scale - h * scale * (scaleY - 1f) / 2f;
        DrawRect(new Rectangle((int)left, (int)top, Math.Max(1, (int)(w * scale * scaleX)), Math.Max(1, (int)(h * scale * scaleY))), color);
    }

    // The view transform of the current Draw pass; the aim path reads it one frame stale.
    private float _viewLeftX;
    private float _viewTopY;
    private float _viewScale = 1f;
    private float _originX;
    private float _originY;

    /// <summary>
    /// The wave strip across the top of the view (the story sample's duck-bar pattern), with
    /// the health pips and the dash pip under it on the left and the score/kill readouts on
    /// the right.
    /// </summary>
    private void DrawHud(int originX, int originY, float scale)
    {
        DrawWaveBar(originX, originY, scale);

        // Below the strip: health pips (top left); empty pips read the lost hearts.
        for (var i = 0; i < _dungeon.EffectiveMaxHealth; i++)
        {
            var filled = i < _dungeon.PlayerHealth;
            DrawRect(new Rectangle(originX + (int)(12 * scale) + i * (int)(18 * scale), originY + (int)(30 * scale),
                (int)(12 * scale), (int)(12 * scale)), filled ? Color.IndianRed : Color.DimGray);
        }

        // The dash-ready pip right under the hearts: bright when a dash is available. It
        // reads only once dash is owned — before the upgrade there is no pip at all.
        if (_dungeon.DashUnlocked)
            DrawRect(new Rectangle(originX + (int)(12 * scale), originY + (int)(48 * scale),
                (int)(12 * scale), (int)(6 * scale)), _dungeon.DashReady ? Color.Gold : Color.DimGray);

        // Score / kills (top right column, under the strip).
        DrawReadout(originX, originY, scale, 30, "SCORE", _dungeon.Score);
        DrawReadout(originX, originY, scale, 50, "KILLS", _dungeon.Kills);
    }

    /// <summary>
    /// The wave strip across the top of the view, the story sample's duck-bar pattern adapted:
    /// a title strip naming the wave, the fill rising with the wave's downed enemies toward
    /// its quota, and the kills-against-quota count right-aligned inside it.
    /// </summary>
    private void DrawWaveBar(int originX, int originY, float scale)
    {
        var x = originX + (int)(8 * scale);
        var y = originY + (int)(8 * scale);
        var w = (int)(DungeonTuning.CameraViewWidth * scale) - (int)(16 * scale);
        var h = (int)(18 * scale);

        DrawRect(new Rectangle(x, y, w, h), Color.Black * 0.7f);

        // The fill rises with the wave's kills; its full width is the wave's quota.
        var progress = Math.Clamp((float)_dungeon.WaveKills / _dungeon.WaveKillQuota, 0f, 1f);
        var fillWidth = (int)(w * progress);
        if (fillWidth > 0)
            DrawRect(new Rectangle(x, y, fillWidth, h),
                progress > 0.8f ? Color.Gold : Color.LightGreen);

        DrawGlyphText(x + (int)(6 * scale), y + (int)(2 * scale), 1, $"WAVE {_dungeon.WaveNumber}", Color.White);

        var quotaText = $"{_dungeon.WaveKills}/{_dungeon.WaveKillQuota}";
        var quotaWidth = MeasureGlyphText(quotaText, 1);
        DrawGlyphText(x + w - (int)(6 * scale) - quotaWidth, y + (int)(2 * scale), 1, quotaText, Color.White);
    }

    /// <summary>Right-aligned label/value readout under the wave strip, measured off the real font.</summary>
    private void DrawReadout(int originX, int originY, float scale, int y, string label, int value)
    {
        var y0 = originY + (int)(y * scale);
        var valueText = value.ToString();
        var gap = (int)(6 * scale);
        var totalWidth = MeasureGlyphText(label, 1) + gap + MeasureGlyphText(valueText, 1);
        var x = originX + (int)((DungeonTuning.CameraViewWidth - 12f) * scale) - totalWidth;
        x = DrawGlyphText(x, y0, 1, label, Color.Gray);
        DrawGlyphText(x + gap, y0, 1, valueText, Color.White);
    }

    private void DrawUpgradeMenu(int originX, int originY, float scale)
    {
        // A dim panel, so the field reads as paused behind the choices.
        DrawRect(new Rectangle(originX, originY, (int)(DungeonTuning.CameraViewWidth * scale), (int)(DungeonTuning.CameraViewHeight * scale)),
            new Color(8, 6, 12) * 0.7f);

        var choices = _dungeon.PendingChoices;
        var boxW = (int)(150 * scale);
        var boxH = (int)(120 * scale);
        var gap = (int)(20 * scale);
        var startX = originX + ((int)(DungeonTuning.CameraViewWidth * scale) - choices.Count * boxW - (choices.Count - 1) * gap) / 2;
        for (var slot = 0; slot < choices.Count; slot++)
        {
            var choice = choices[slot];
            var boxX = startX + slot * (boxW + gap);
            var boxY = originY + (int)(120 * scale);
            DrawRect(new Rectangle(boxX, boxY, boxW, boxH), new Color(30, 25, 38));
            DrawRect(new Rectangle(boxX, boxY, boxW, (int)(2 * scale)), Color.Gold);

            var centerX = boxX + boxW / 2;

            // The name, centered and sized to the box (the old scale 2 overflowed it).
            DrawCenteredText(centerX, boxY + (int)(10 * scale), 1, choice.Name, Color.White);

            // The level pips, centered as a row.
            var pipRow = choice.MaxLevel * (int)(14 * scale) - (int)(4 * scale);
            var pipX = boxX + (boxW - pipRow) / 2;
            for (var i = 0; i < choice.MaxLevel; i++)
                DrawRect(new Rectangle(pipX + i * (int)(14 * scale), boxY + (int)(36 * scale),
                    (int)(10 * scale), (int)(10 * scale)), i < choice.Level ? Color.Gold : Color.DimGray);

            // The pitch, centered and word-wrapped into the box's width.
            DrawCenteredWrapped(centerX, boxY + (int)(58 * scale), 1, choice.Description,
                boxW - (int)(20 * scale), Color.Gray);

            // The slot number that buys this choice (keyboard 1/2/3, pad A/B/X).
            DrawDigit(boxX + boxW - (int)(22 * scale), boxY + boxH - (int)(26 * scale), (int)(14 * scale), slot + 1, Color.CornflowerBlue);
        }
    }

    private void DrawRunOver(int originX, int originY, float scale)
    {
        DrawRect(new Rectangle(originX, originY, (int)(DungeonTuning.CameraViewWidth * scale), (int)(DungeonTuning.CameraViewHeight * scale)),
            new Color(8, 6, 12) * 0.8f);

        // Every line centers on the view's middle; the offsets below only space the rows.
        var centerX = originX + (int)(DungeonTuning.CameraViewWidth * scale) / 2;

        DrawCenteredText(centerX, originY + (int)(100 * scale), 3, "RUN OVER", Color.IndianRed);
        DrawCenteredStat(centerX, originY + (int)(160 * scale), 2, "SCORE", _dungeon.Score);
        DrawCenteredStat(centerX, originY + (int)(190 * scale), 2, "KILLS", _dungeon.Kills);
        DrawCenteredStat(centerX, originY + (int)(220 * scale), 2, "TIME", (int)_dungeon.RunTimeSeconds);
        DrawCenteredText(centerX, originY + (int)(270 * scale), 2, "PRESS ENTER OR START", Color.CornflowerBlue);
    }

    /// <summary>Draws one 3x5 pixel glyph scaled; returns the next x. No font asset needed.</summary>
    private int DrawGlyph(int x, int y, int scale, char c, Color color)
    {
        if (!Glyphs.TryGetValue(c, out var rows))
            return x + (c == ' ' ? 2 * scale : 0);
        for (var row = 0; row < rows.Length; row++)
        for (var col = 0; col < 3; col++)
        {
            if ((rows[row] & (1 << (2 - col))) == 0)
                continue;
            DrawRect(new Rectangle(x + col * scale, y + row * scale, scale, scale), color);
        }
        return x + 4 * scale;
    }

    /// <summary>The laid-out width of the text at the given scale, in screen pixels.</summary>
    private int MeasureGlyphText(string text, int scale) =>
        (int)(BmFontText.Layout(_hudFont, text).Width * scale * HudTextScale);

    /// <summary>Draws the text centered on the given x; the run-over screen's alignment primitive.</summary>
    private void DrawCenteredText(int centerX, int y, int scale, string text, Color color) =>
        DrawGlyphText(centerX - MeasureGlyphText(text, scale) / 2, y, scale, text, color);

    /// <summary>One centered label/value line, the label gray and the value white.</summary>
    private void DrawCenteredStat(int centerX, int y, int scale, string label, int value)
    {
        var valueText = value.ToString();
        var gap = (int)(6 * scale);
        var totalWidth = MeasureGlyphText(label, scale) + gap + MeasureGlyphText(valueText, scale);
        var x = DrawGlyphText(centerX - totalWidth / 2, y, scale, label, Color.Gray);
        DrawGlyphText(x + gap, y, scale, valueText, Color.White);
    }

    /// <summary>Greedy word wrap measured through the HUD font, at the given screen width.</summary>
    private List<string> WrapGlyphText(string text, int maxWidth, int scale)
    {
        var lines = new List<string>();
        var current = "";
        foreach (var word in text.Split(' '))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && MeasureGlyphText(candidate, scale) > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }
        lines.Add(current);
        return lines;
    }

    /// <summary>Draws the text centered and word-wrapped at the given width, each line centered.</summary>
    private void DrawCenteredWrapped(int centerX, int y, int scale, string text, int maxWidth, Color color)
    {
        var lineAdvance = (int)(_hudFont.LineHeight * scale * HudTextScale);
        var lineY = y;
        foreach (var line in WrapGlyphText(text, maxWidth, scale))
        {
            DrawCenteredText(centerX, lineY, scale, line, color);
            lineY += lineAdvance;
        }
    }

    private int DrawGlyphText(int x, int y, int scale, string text, Color color)
    {
        var layout = BmFontText.Layout(_hudFont, text);
        var scaleToHud = scale * HudTextScale;
        foreach (var p in layout.Glyphs)
        {
            var dest = new Rectangle(
                x + (int)(p.X * scaleToHud), y + (int)(p.Y * scaleToHud),
                (int)(p.Glyph.Width * scaleToHud), (int)(p.Glyph.Height * scaleToHud));
            if (dest.Width > 0 && dest.Height > 0)
                _spriteBatch!.Draw(_hudFontAtlas, dest,
                    new Rectangle(p.Glyph.X, p.Glyph.Y, p.Glyph.Width, p.Glyph.Height),
                    color);
        }
        return x + (int)(layout.Width * scaleToHud);
    }

    /// <summary>Seven-segment digit readout (the concurrency example's no-asset pattern).</summary>
    private void DrawDigit(int x, int y, int size, int digit, Color color)
    {
        var seg = Math.Max(2, size / 7);
        var on = digit switch
        {
            0 => new[] { true, true, true, false, true, true, true },
            1 => new[] { false, false, true, false, false, true, false },
            2 => new[] { true, false, true, true, true, false, true },
            3 => new[] { true, false, true, true, false, true, true },
            4 => new[] { false, true, true, true, false, true, false },
            5 => new[] { true, true, false, true, false, true, true },
            6 => new[] { true, true, false, true, true, true, true },
            7 => new[] { true, false, true, false, false, true, false },
            8 => new[] { true, true, true, true, true, true, true },
            9 => new[] { true, true, true, true, false, true, true },
            _ => new[] { false, false, false, false, false, false, false },
        };
        if (on[0]) DrawRect(new Rectangle(x + seg, y, size - 2 * seg, seg), color);
        if (on[1]) DrawRect(new Rectangle(x, y + seg, seg, size / 2 - seg), color);
        if (on[2]) DrawRect(new Rectangle(x + size - seg, y + seg, seg, size / 2 - seg), color);
        if (on[3]) DrawRect(new Rectangle(x + seg, y + size / 2, size - 2 * seg, seg), color);
        if (on[4]) DrawRect(new Rectangle(x, y + size / 2 + seg, seg, size / 2 - seg), color);
        if (on[5]) DrawRect(new Rectangle(x + size - seg, y + size / 2, seg, size / 2 - seg), color);
        if (on[6]) DrawRect(new Rectangle(x + seg, y + size - seg, size - 2 * seg, seg), color);
    }

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);

    /// <summary>3x5 pixel glyphs (bit 2 = left column), the letters the HUD labels need.</summary>
    private static readonly IReadOnlyDictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
    {
        ['A'] = new byte[] { 0b111, 0b101, 0b111, 0b101, 0b101 },
        ['B'] = new byte[] { 0b110, 0b101, 0b110, 0b101, 0b110 },
        ['C'] = new byte[] { 0b111, 0b100, 0b100, 0b100, 0b111 },
        ['D'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b110 },
        ['E'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b111 },
        ['F'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b100 },
        ['G'] = new byte[] { 0b111, 0b100, 0b101, 0b101, 0b111 },
        ['H'] = new byte[] { 0b101, 0b101, 0b111, 0b101, 0b101 },
        ['I'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b111 },
        ['K'] = new byte[] { 0b101, 0b110, 0b100, 0b110, 0b101 },
        ['L'] = new byte[] { 0b100, 0b100, 0b100, 0b100, 0b111 },
        ['M'] = new byte[] { 0b101, 0b111, 0b111, 0b101, 0b101 },
        ['N'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b101 },
        ['O'] = new byte[] { 0b111, 0b101, 0b101, 0b101, 0b111 },
        ['P'] = new byte[] { 0b110, 0b101, 0b110, 0b100, 0b100 },
        ['R'] = new byte[] { 0b111, 0b101, 0b110, 0b101, 0b101 },
        ['S'] = new byte[] { 0b111, 0b100, 0b111, 0b001, 0b111 },
        ['T'] = new byte[] { 0b111, 0b010, 0b010, 0b010, 0b010 },
        ['U'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b111 },
        ['V'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b010 },
        ['W'] = new byte[] { 0b101, 0b101, 0b111, 0b111, 0b101 },
        ['X'] = new byte[] { 0b101, 0b101, 0b010, 0b101, 0b101 },
    };
}
