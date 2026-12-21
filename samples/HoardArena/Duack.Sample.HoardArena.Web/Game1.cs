using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Duack;
using Duack.KNI;
using Duack.Sample.HoardArena;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Platform.Input;

namespace Duack.Sample.HoardArena.Web;

/// <summary>
/// KNI/BlazorGL web counterpart of the hoarde arena: same engine-free <see cref="ArenaController"/>,
/// same placeholder-rectangle rendering — but music rides the platform <c>MediaPlayer</c>
/// (HTML &lt;audio&gt;) and SFX ride <see cref="WebAudioSfxBackend"/> (WebAudio
/// <c>AudioBufferSourceNode</c>). Input: WASD/arrows or left-stick/D-pad move, Space/J or
/// A/right-trigger holds fire — the boot screen also starts from any pad button (#160).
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

    private AudioLibrary _library = null!;
    private MusicManager _manager = null!;
    private SfxManager _sfx = null!;
    private readonly ArenaController _arena = new();

    private bool _musicStarted;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        // The Blazor host ticks Game.Tick() from requestAnimationFrame. KNI's fixed step
        // drains a slow tick into up to 29 catch-up updates of TargetElapsedTime each, so a
        // browser delivering rAF at a few fps runs the simulation many times faster than
        // wall-clock. Variable step makes exactly one update per tick with the real elapsed
        // time, so the wave-clear delay and every cooldown stay wall-clock accurate.
        IsFixedTimeStep = false;
    }

    protected override void Initialize()
    {
        base.Initialize();

        // Web cannot enumerate directories; rebuild the library from the checked-in manifest.
        AudioLibraryManifest manifest;
        try
        {
            // Try multiple paths since KNI TitleContainer resolution varies by platform.
            Stream? stream = null;
            string[] paths = { "Audio/audio-manifest.json", "Content/Audio/audio-manifest.json" };
            foreach (var p in paths)
            {
                try
                {
                    stream = TitleContainer.OpenStream(p);
                    break;
                }
                catch { }
            }
            if (stream == null)
                throw new FileNotFoundException("audio-manifest.json not found");

            using (stream)
            using (var reader = new StreamReader(stream))
            {
                manifest = AudioLibraryManifestJson.Deserialize(reader.ReadToEnd());
            }
            Console.WriteLine($"[Arena] Loaded manifest: {manifest.Sfx.Count} sfx, {manifest.Tracks.Count} tracks");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Arena] Failed to load manifest: {ex.Message}");
            manifest = new AudioLibraryManifest { Sfx = new List<string>(), Tracks = new List<string>() };
        }
        _library = AudioLibrary.FromManifest(manifest);

        var playlists = ArenaAudio.BuildPlaylists(_library);
        var config = ArenaAudio.BuildConfig();

        // KNI adapter: platform MediaPlayer (HTML <audio>) for music.
        var backend = new MediaPlayerMusicBackend(
            new KniMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg");
        _manager = new MusicManager(backend, new MusicPlaylistController(playlists), config.Music,
            masterVolume: config.Buses[BusNames.Master].Volume);

        // WebAudio SFX backend: one-shots overlap the music track while the sfx duck source
        // dips it on the wave sting. Cue URLs are relative to the app root; the WAV files live
        // in wwwroot/Content/Audio/SFX/.
        var sfxUrls = _library.Sfx.Select(cue => new KeyValuePair<string, string>(
            cue, $"Content/Audio/SFX/{cue}.wav"));
        var sfxBackend = new WebAudioSfxBackend(new WebAudioNative(), sfxUrls);
        // Voice limits: same cap as the story web head, so a heavy burst cannot saturate
        // WebAudio. DefaultVoiceSeconds is the authored lifetime; aged by SfxManager.Update.
        _sfx = new SfxManager(_library, sfxBackend, _manager, "sfx",
            masterVolume: config.Buses[BusNames.Master].Volume,
            sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
            sfxConfig: config.Sfx,
            voiceLimits: new VoiceLimitConfig
            {
                GlobalMaxVoices = 8,
                DefaultVoiceSeconds = 1.0f,
                DefaultStealingPolicy = VoiceStealingPolicy.Oldest,
            });

        // First-track latency: the platform <audio> fetches its OGG on first play — warm the
        // browser HTTP cache for the arena track right after the start gesture, so the first
        // play starts from cache. The SFX buffers are already fully decoded by the backend's
        // constructor call above.
        sfxBackend.WarmHttpCache(_library.Tracks
            .Select(track => $"Content/Audio/Tracks/{track}.ogg")
            .ToArray());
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
        // Voice lifetimes must age on the same unscaled dt: the authored limits never expire
        // otherwise, and one sustained burst would saturate the cap forever (#38).
        _sfx.Update(dt);

        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        // Start music on first update — the user already gestured (boot-screen click or pad
        // press), so browser autoplay policy is satisfied.
        if (!_musicStarted)
        {
            _musicStarted = true;
            _manager.Play(ArenaAudio.ArenaPlaylist);
        }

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

        var shoot = keyboard.IsKeyDown(Keys.Space) || keyboard.IsKeyDown(Keys.J) ||
                    (pad.IsConnected && (pad.Buttons.A == ButtonState.Pressed || pad.Triggers.Right > 0.5f));

        return new ArenaInput(Math.Clamp(moveX, -1f, 1f), Math.Clamp(moveY, -1f, 1f), shoot);
    }

    /// <summary>Feeds one arena frame into the audio system: the cue plays through the sfx path.</summary>
    private void ApplyFrame(in ArenaFrame frame)
    {
        if (frame.Sfx is null)
            return;

        // Shots ride the standard sfx path without ducking (a machine-gun duck pulse would
        // pump the music); the wave-spawn sting ducks — the gameplay event the later
        // gameplay-driven mix states build on (#171).
        var duck = frame.Sfx == ArenaController.WaveSpawnCue;
        _sfx.Play(frame.Sfx, frame.Pitch, duck: duck);
    }

    protected override void Draw(GameTime gameTime)
    {
        var viewport = GraphicsDevice.Viewport;
        GraphicsDevice.Clear(new Color(24, 20, 30));

        _spriteBatch!.Begin(samplerState: SamplerState.PointClamp);

        var scale = MathF.Min(viewport.Width / ArenaController.ArenaWidth, viewport.Height / ArenaController.ArenaHeight);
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
        var scale = MathF.Min(viewport.Width / ArenaController.ArenaWidth, viewport.Height / ArenaController.ArenaHeight);
        var originX = (int)((viewport.Width - ArenaController.ArenaWidth * scale) / 2);
        var originY = (int)((viewport.Height - ArenaController.ArenaHeight * scale) / 2);
        DrawRect(
            new Rectangle(
                (int)(originX + x * scale - size * scale / 2),
                (int)(originY + y * scale - size * scale / 2),
                Math.Max(1, (int)(size * scale)),
                Math.Max(1, (int)(size * scale))),
            color);
    }

    /// <summary>Wave and score readout as pixel glyphs, plus the wave-clear countdown bar.</summary>
    private void DrawHud(int originX, int originY, float scale)
    {
        var hudX = originX + (int)(12 * scale);
        var hudY = originY + (int)(12 * scale);

        DrawGlyphText(hudX, hudY, 2, "WAVE", Color.White);
        DrawNumber(hudX + 70, hudY - 2, 14, _arena.Wave, Color.White);

        DrawGlyphText(hudX + 130, hudY, 2, "SCORE", Color.White);
        DrawNumber(hudX + 220, hudY - 2, 14, _arena.Score, Color.White);

        if (_arena.Phase == ArenaPhase.WaveClear)
        {
            DrawGlyphText(hudX, hudY + 30, 2, "WAVE CLEAR", Color.Lime);
            var barWidth = (int)(120 * scale);
            var fill = (int)(barWidth * Math.Clamp(_arena.WaveClearCountdown / ArenaController.WaveClearDelaySeconds, 0f, 1f));
            DrawRect(new Rectangle(hudX, hudY + 48, barWidth, (int)(6 * scale)), Color.Black * 0.6f);
            DrawRect(new Rectangle(hudX, hudY + 48, fill, (int)(6 * scale)), Color.Lime);
        }
    }

    /// <summary>Draws one 3x5 pixel glyph scaled; returns the next x. No font asset needed.</summary>
    private int DrawGlyph(int x, int y, int scale, char c, Color color)
    {
        if (!Glyphs.TryGetValue(c, out var rows))
            return x;
        for (var row = 0; row < rows.Length; row++)
        for (var col = 0; col < 3; col++)
        {
            if ((rows[row] & (1 << (2 - col))) == 0)
                continue;
            DrawRect(new Rectangle(x + col * scale, y + row * scale, scale, scale), color);
        }
        return x + 4 * scale;
    }

    private void DrawGlyphText(int x, int y, int scale, string text, Color color)
    {
        foreach (var c in text)
            x = DrawGlyph(x, y, scale, c, color);
    }

    /// <summary>Non-negative integer readout in scaled digit glyphs, so no font asset is needed.</summary>
    private void DrawNumber(int x, int y, int size, int value, Color color)
    {
        foreach (var c in value.ToString())
        {
            DrawDigit(x, y, size, c - '0', color);
            x += size + 4;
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
        if (on[5]) DrawRect(new Rectangle(x + size - seg, y + size / 2 + seg, seg, size / 2 - seg), color);
        if (on[6]) DrawRect(new Rectangle(x + seg, y + size - seg, size - 2 * seg, seg), color);
    }

    /// <summary>3x5 pixel glyphs (bit 2 = left column), the letters the HUD labels need.</summary>
    private static readonly IReadOnlyDictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>
    {
        ['A'] = new byte[] { 0b111, 0b101, 0b111, 0b101, 0b101 },
        ['C'] = new byte[] { 0b111, 0b100, 0b100, 0b100, 0b111 },
        ['D'] = new byte[] { 0b110, 0b101, 0b101, 0b101, 0b110 },
        ['E'] = new byte[] { 0b111, 0b100, 0b111, 0b100, 0b111 },
        ['L'] = new byte[] { 0b100, 0b100, 0b100, 0b100, 0b111 },
        ['O'] = new byte[] { 0b111, 0b101, 0b101, 0b101, 0b111 },
        ['R'] = new byte[] { 0b111, 0b101, 0b110, 0b101, 0b101 },
        ['S'] = new byte[] { 0b111, 0b100, 0b111, 0b001, 0b111 },
        ['V'] = new byte[] { 0b101, 0b101, 0b101, 0b101, 0b010 },
        ['W'] = new byte[] { 0b101, 0b101, 0b111, 0b111, 0b101 },
    };

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);

    /// <inheritdoc />
    public new void Dispose()
    {
        base.Dispose();
    }
}
