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
/// <c>AudioBufferSourceNode</c>). Each kill draws a variation cue from the authored bag (#275)
/// and the active-voice counter with its slot bars shows the global cap the limiter enforces.
/// Input: WASD/arrows or left-stick/D-pad move, Space/J or A/right-trigger holds fire —
/// the boot screen also starts from any pad button (#160).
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
    private readonly PixelGlyphHud _hud = new();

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
        _sfx = new SfxManager(_library, sfxBackend, _manager, "sfx",
            masterVolume: config.Buses[BusNames.Master].Volume,
            sfxBusVolume: config.Buses[BusNames.Sfx].Volume,
            sfxConfig: config.Sfx,
            voiceLimits: ArenaAudio.BuildVoiceLimits());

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
            var fill = (int)(barWidth * Math.Clamp(_arena.WaveClearCountdown / ArenaController.WaveClearDelaySeconds, 0f, 1f));
            DrawRect(new Rectangle(hudX, hudY + 48, barWidth, (int)(6 * scale)), Color.Black * 0.6f);
            DrawRect(new Rectangle(hudX, hudY + 48, fill, (int)(6 * scale)), Color.Lime);
        }

        foreach (var rect in _hud.Frame)
            DrawRect(new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), ToColor(rect.Color));
    }

    private static Color ToColor(in HudColor color) => new(color.R, color.G, color.B, color.A);

    private void DrawRect(Rectangle rect, Color color) =>
        _spriteBatch!.Draw(_pixel, rect, color);

    /// <inheritdoc />
    public new void Dispose()
    {
        base.Dispose();
    }
}
