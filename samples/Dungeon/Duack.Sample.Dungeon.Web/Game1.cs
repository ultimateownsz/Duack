using System;
using Duack.Sample.Dungeon;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Platform.Input;

namespace Duack.Sample.Dungeon.Web;

/// <summary>
/// KNI/BlazorGL web counterpart of the dungeon head: the same engine-free
/// <see cref="DungeonController"/>, the same placeholder-rectangle rendering of the camera
/// rig, hit-stop, squash &amp; stretch, and particles (#286). The game runs silent by design;
/// the boot screen's press-anywhere start is the browser's audio unlock the later audio
/// layer starts audible behind (#175, #177).
///
/// <para>Keyboard: WASD or arrows move, Space/J/LeftShift dashes. Gamepad: left stick or
/// D-pad moves, A/B/right-trigger dashes.</para>
/// </summary>
public class Game1 : Game, IDisposable
{
    static Game1()
    {
        // The Blazor head's reflection-based factory discovery logs "InputFactory not found"
        // and leaves gamepad (and keyboard) unrouted; register the platform factory explicitly
        // so GamePad.GetState and Keyboard.GetState reach the browser (#160 evidence).
        InputFactory.RegisterInputFactory(new ConcreteInputFactory());
    }

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;

    private readonly DungeonController _dungeon = new();
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _clock;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // The Blazor host ticks Game.Tick() from requestAnimationFrame. KNI's fixed step
        // drains a slow tick into up to 29 catch-up updates of TargetElapsedTime each, so a
        // browser delivering rAF at a few fps runs the simulation many times faster than
        // wall-clock. Variable step makes exactly one update per tick with the real elapsed
        // time, so the dash cooldown and every authored duration stay wall-clock accurate.
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += dt;

        var keyboard = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);
        _dungeon.Update(dt, ReadInput(keyboard, pad));
        _previousKeyboard = keyboard;
        _previousPad = pad;

        base.Update(gameTime);
    }

    /// <summary>
    /// Keyboard and gamepad land on the same <see cref="DungeonInput"/>; the dash fires on
    /// the press, not the hold (the core's cooldown would otherwise re-fire on every held
    /// frame).
    /// </summary>
    private DungeonInput ReadInput(KeyboardState keyboard, GamePadState pad)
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

        var dashHeld = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.J) ||
                       keyboard.IsKeyDown(Keys.LeftShift) ||
                       (pad.IsConnected && (pad.Buttons.A == ButtonState.Pressed ||
                                            pad.Buttons.B == ButtonState.Pressed ||
                                            pad.Triggers.Right > 0.5f));
        var dashHeldBefore = _previousKeyboard.IsKeyDown(Keys.Space) || _previousKeyboard.IsKeyDown(Keys.J) ||
                             _previousKeyboard.IsKeyDown(Keys.LeftShift) ||
                             (_previousPad.IsConnected && (_previousPad.Buttons.A == ButtonState.Pressed ||
                                                           _previousPad.Buttons.B == ButtonState.Pressed ||
                                                           _previousPad.Triggers.Right > 0.5f));

        return new DungeonInput(Math.Clamp(moveX, -1f, 1f), Math.Clamp(moveY, -1f, 1f), dashHeld && !dashHeldBefore);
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
        var originX = (int)((viewport.Width - DungeonTuning.CameraViewWidth * scale) / 2);
        var originY = (int)((viewport.Height - DungeonTuning.CameraViewHeight * scale) / 2);

        // The world floor, so the camera travel and shake are visible against the bounds.
        DrawWorldRect(originX, originY, scale, DungeonTuning.WorldWidth / 2f, DungeonTuning.WorldHeight / 2f,
            DungeonTuning.WorldWidth, DungeonTuning.WorldHeight, new Color(30, 25, 38));

        foreach (var particle in _dungeon.Particles)
            DrawWorldRect(originX, originY, scale, particle.X, particle.Y, particle.Size, particle.Size,
                Color.Gold * particle.Life01);

        foreach (var enemy in _dungeon.Enemies)
            DrawWorldRect(originX, originY, scale, enemy.X, enemy.Y, DungeonTuning.EnemyRadius * 2f, DungeonTuning.EnemyRadius * 2f, Color.OrangeRed);

        // The player, squashed and stretched by the core's pose; it flickers while
        // invulnerable so the i-frame window reads on screen.
        if (!(_dungeon.PlayerInvulnerable && (int)(_clock * 10f) % 2 == 0))
            DrawWorldRectScaled(originX, originY, scale, _dungeon.PlayerX, _dungeon.PlayerY,
                DungeonTuning.PlayerHalf * 2f, DungeonTuning.PlayerHalf * 2f,
                _dungeon.PlayerScaleX, _dungeon.PlayerScaleY, Color.CornflowerBlue);

        DrawHud(originX, originY, scale);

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

    // The view origin of the current Draw pass; set once before the bodies draw.
    private float _viewLeftX;
    private float _viewTopY;

    /// <summary>Health pips (top left) and the kill count (top right) as HUD rectangles.</summary>
    private void DrawHud(int originX, int originY, float scale)
    {
        for (var i = 0; i < DungeonTuning.PlayerMaxHealth; i++)
        {
            var filled = i < _dungeon.PlayerHealth;
            DrawRect(new Rectangle(originX + (int)(12 * scale) + i * (int)(18 * scale), originY + (int)(12 * scale),
                (int)(12 * scale), (int)(12 * scale)), filled ? Color.IndianRed : Color.DimGray);
        }

        var digits = _dungeon.Kills.ToString();
        var x = originX + (int)(DungeonTuning.CameraViewWidth * scale) - (int)(12 * scale) - digits.Length * (int)(16 * scale);
        foreach (var c in digits)
        {
            DrawDigit(x, originY + (int)(12 * scale), (int)(12 * scale), c - '0', Color.White);
            x += (int)(16 * scale);
        }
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

    public void Dispose()
    {
        _pixel?.Dispose();
        _spriteBatch?.Dispose();
        GC.SuppressFinalize(this);
    }
}
