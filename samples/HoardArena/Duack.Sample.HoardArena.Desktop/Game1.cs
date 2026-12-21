using System;
using System.Collections.Generic;
using System.IO;
using Duack;
using Duack.MonoGame;
using Duack.Sample.HoardArena;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.HoardArena.Desktop;

public static class Program
{
    public static void Main() => new Game1().Run();
}

/// <summary>
/// MonoGame DesktopGL head of the hoarde arena: placeholder rectangles over the engine-free
/// <see cref="ArenaController"/> — waves of homing enemies, cooldown-gated shooting, enemy
/// health, points, and the wave-clear/next-wave seam the later gameplay-driven mix states
/// (#171) ride. Music loops the battle track through <see cref="MusicManager"/>; every shot
/// plays the shoot cue through the standard <see cref="SfxManager"/> sfx path (no duck),
/// each kill draws a variation cue from the authored bag (#275), the wave-spawn sting ducks
/// the music, and the active-voice counter with its slot bars shows the global cap the
/// limiter enforces.
///
/// <para>Keyboard: WASD or arrows move, Space or J holds fire, Esc quits. Gamepad: left
/// stick or D-pad moves, A (or the right trigger) holds fire.</para>
/// </summary>
public class Game1 : Game
{
    // Scan the app base dir (where the csproj copied Content), not the working directory —
    // `dotnet run` from the repo root must find the same files TitleContainer loads.
    private static readonly string AudioRoot = Path.Combine(AppContext.BaseDirectory, "Content", "Audio");

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;

    private AudioLibrary _library = null!;
    private MusicManager _manager = null!;
    private SfxManager _sfx = null!;
    private readonly ArenaController _arena = new();
    private readonly PixelGlyphHud _hud = new();

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();

        // --- Discover the two-directory convention (no cue is registered by hand) ---
        _library = AudioLibrary.ScanDirectory(AudioRoot);
        Console.WriteLine($"[Arena] discovered sfx: [{string.Join(", ", _library.Sfx)}]");
        Console.WriteLine($"[Arena] discovered tracks: [{string.Join(", ", _library.Tracks)}]");

        var playlists = ArenaAudio.BuildPlaylists(_library);
        var config = ArenaAudio.BuildConfig();

        // --- Wire the desktop adapters: music + one-shot sfx over one clip library ---
        var clips = new SoundEffectClipLibrary(_library);
        _manager = new MusicManager(
            new SoundEffectMusicBackend(clips),
            new MusicPlaylistController(playlists),
            config.Music,
            masterVolume: config.Buses[BusNames.Master].Volume);
        _sfx = new SfxManager(
            _library,
            new SoundEffectSfxBackend(clips),
            _manager,
            masterVolume: config.Buses[BusNames.Master].Volume,
            sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
            sfxConfig: config.Sfx,
            voiceLimits: ArenaAudio.BuildVoiceLimits());

        _manager.Play(ArenaAudio.ArenaPlaylist);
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

        _manager.Update(dt);
        _sfx.Update(dt);

        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        var frame = _arena.Update(dt, ReadInput());
        ApplyFrame(frame);

        base.Update(gameTime);
    }

    /// <summary>
    /// Keyboard and gamepad land on the same <see cref="ArenaInput"/>: WASD/arrows or
    /// left-stick/D-pad move, Space/J or A/right-trigger holds fire.
    /// </summary>
    private ArenaInput ReadInput()
    {
        var keyboard = Keyboard.GetState();
        var pad = GamePad.GetState(PlayerIndex.One);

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
            if (System.MathF.Abs(stickX) > 0.25f || System.MathF.Abs(stickY) > 0.25f)
            {
                moveX += stickX;
                moveY -= stickY;
            }
            if (pad.DPad.Left == ButtonState.Pressed) moveX -= 1f;
            if (pad.DPad.Right == ButtonState.Pressed) moveX += 1f;
            if (pad.DPad.Up == ButtonState.Pressed) moveY -= 1f;
            if (pad.DPad.Down == ButtonState.Pressed) moveY += 1f;
        }

        var shoot = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.J) ||
                    (pad.IsConnected && (pad.Buttons.A == ButtonState.Pressed || pad.Triggers.Right > 0.5f));

        return new ArenaInput(System.Math.Clamp(moveX, -1f, 1f), System.Math.Clamp(moveY, -1f, 1f), shoot);
    }

    /// <summary>Feeds one arena frame into the audio system.</summary>
    private void ApplyFrame(in ArenaFrame frame)
    {
        // Shots ride the standard sfx path without ducking (a machine-gun duck pulse would
        // pump the music); kill cues draw from the authored bag (#275) so cue variation is
        // audible under gameplay; the wave-spawn sting ducks — the gameplay event the later
        // gameplay-driven mix states build on (#171).
        var duck = frame.Sfx == ArenaController.WaveSpawnCue;
        if (frame.Sfx is not null)
            _sfx.Play(frame.Sfx, frame.Pitch, duck: duck);
        if (frame.KillCues is not null)
            foreach (var killCue in frame.KillCues)
                _sfx.Play(killCue, duck: false);
    }

    protected override void Draw(GameTime gameTime)
    {
        var viewport = GraphicsDevice.Viewport;
        GraphicsDevice.Clear(new Color(24, 20, 30));

        _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);

        // The logical 640x480 arena, scaled and centered in the viewport.
        var scale = System.MathF.Min(viewport.Width / ArenaController.ArenaWidth, viewport.Height / ArenaController.ArenaHeight);
        var originX = (int)((viewport.Width - ArenaController.ArenaWidth * scale) / 2);
        var originY = (int)((viewport.Height - ArenaController.ArenaHeight * scale) / 2);

        DrawRect(new Rectangle(originX, originY, (int)(ArenaController.ArenaWidth * scale), (int)(ArenaController.ArenaHeight * scale)), new Color(40, 34, 50));

        foreach (var enemy in _arena.Enemies)
            DrawArenaRect(enemy.X, enemy.Y, EnemyDrawSize, Color.OrangeRed);

        foreach (var bullet in _arena.Bullets)
            DrawArenaRect(bullet.X, bullet.Y, 6, Color.Yellow);

        DrawArenaRect(_arena.PlayerX, _arena.PlayerY, EnemyDrawSize, Color.CornflowerBlue);

        DrawHud(originX, originY, scale);

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private const int EnemyDrawSize = 28;

    private void DrawArenaRect(float x, float y, int size, Color color)
    {
        var viewport = GraphicsDevice.Viewport;
        var scale = System.MathF.Min(viewport.Width / ArenaController.ArenaWidth, viewport.Height / ArenaController.ArenaHeight);
        var originX = (int)((viewport.Width - ArenaController.ArenaWidth * scale) / 2);
        var originY = (int)((viewport.Height - ArenaController.ArenaHeight * scale) / 2);
        DrawRect(
            new Rectangle(
                (int)(originX + x * scale - size * scale / 2),
                (int)(originY + y * scale - size * scale / 2),
                System.Math.Max(1, (int)(size * scale)),
                System.Math.Max(1, (int)(size * scale))),
            color);
    }

    /// <summary>Wave, score, and the active-voice counter, drawn by the engine-free pixel-glyph renderer (#275).</summary>
    private void DrawHud(int originX, int originY, float scale)
    {
        var hudX = originX + (int)(12 * scale);
        var hudY = originY + (int)(12 * scale);
        var activeVoices = _sfx.ActiveVoiceCount;

        _hud.Begin();
        _hud.Text(hudX, hudY, 2, "WAVE", HudColor.White);
        _hud.Number(hudX + 70, hudY - 2, 14, _arena.Wave, HudColor.White);

        _hud.Text(hudX + 130, hudY, 2, "SCORE", HudColor.White);
        _hud.Number(hudX + 220, hudY - 2, 14, _arena.Score, HudColor.White);

        // The active-voice counter: digits plus one slot bar per capped voice, so the
        // voice limit is visible even without listening (#275).
        _hud.Text(hudX + 330, hudY, 2, "VOICES", HudColor.White);
        _hud.Counter(hudX + 440, hudY - 2, 14, activeVoices, HudColor.White);
        _hud.VoiceSlots(hudX, originY + (int)((ArenaController.ArenaHeight - 30) * scale),
            (int)(20 * scale), (int)(8 * scale), (int)(4 * scale),
            activeVoices, ArenaAudio.GlobalVoiceCap, HudColor.OrangeRed, HudColor.Dim);

        if (_arena.Phase == ArenaPhase.WaveClear)
        {
            _hud.Text(hudX, hudY + 30, 2, "WAVE CLEAR", HudColor.Lime);
            var barWidth = (int)(120 * scale);
            var fill = (int)(barWidth * System.Math.Clamp(_arena.WaveClearCountdown / ArenaController.WaveClearDelaySeconds, 0f, 1f));
            DrawRect(new Rectangle(hudX, hudY + 48, barWidth, (int)(6 * scale)), Color.Black * 0.6f);
            DrawRect(new Rectangle(hudX, hudY + 48, fill, (int)(6 * scale)), Color.Lime);
        }

        foreach (var rect in _hud.Frame)
            DrawRect(new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), ToColor(rect.Color));
    }

    private static Color ToColor(in HudColor color) => new(color.R, color.G, color.B, color.A);

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);
}
