using System;
using System.IO;
using System.Linq;
using Duack;
using Duack.MonoGame;
using Duack.Sample.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Crossfade.Desktop;

public static class Program
{
    public static void Main() => new Game1().Run();
}

/// <summary>
/// The desktop head of the crossfade sample: MonoGame DesktopGL wiring only — the audio
/// adapters, the manifest, and the input translation. Every piece of behavior (tracks,
/// presets, transport, focus actions, badge) lives in the engine-free
/// <see cref="CrossfadeSample"/> core the web head shares (#250). The controls mirror
/// the web page exactly: keys 1/2/3 select tracks, Space next, X crossfade toggle,
/// P play/pause, S stop, Esc quits; the pad moves the same focus (A activates, B stop,
/// X crossfade, Y play/pause, LB/RB duration presets, LT/RT previous/next track, the
/// stick adjusts the volume while the volume row is highlighted).
/// </summary>
public class Game1 : Game
{
    // The shared content tree copied by the csproj (single audio source of truth, the
    // same tree the web head publishes from; the HUD atlas is the committed BMFont pair).
    private static readonly string AudioRoot = Path.Combine(AppContext.BaseDirectory, "Content", "Audio");

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch? _spriteBatch;
    private Texture2D _pixel = null!;
    private BmFont _hudFont = null!;
    private Texture2D _hudFontAtlas = null!;

    private CrossfadeSample _sample = null!;
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _previousStickY;
    private float _previousStickX;
    private float _stickAdjustDeadzone = 0.35f;
    private float _stickMoveDeadzone = 0.5f;
    private float _stickAdjustRate = 0.75f;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();

        // Desktop scans the directory tree live (only the browser needs the checked-in
        // manifest); the core takes the manifest shape so both heads construct it alike.
        var library = AudioLibrary.ScanDirectory(AudioRoot);
        Console.WriteLine($"[Sample] discovered sfx: [{string.Join(", ", library.Sfx)}]");
        Console.WriteLine($"[Sample] discovered tracks: [{string.Join(", ", library.Tracks)}]");

        var clips = new SoundEffectClipLibrary(library);
        _sample = new CrossfadeSample(library.ToManifest(), new SoundEffectMusicBackend(clips));
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        // The committed BMFont atlas — no content pipeline, no SpriteFont (#161's recipe).
        using (var reader = new StreamReader(TitleContainer.OpenStream("Content/Fonts/hud.fnt")))
            _hudFont = BmFont.Parse(reader);
        using (var stream = TitleContainer.OpenStream(Path.Combine("Content", "Fonts", _hudFont.PageFile)))
            _hudFontAtlas = Texture2D.FromStream(GraphicsDevice, stream);
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();
        _sample.Update(dt);

        var keyboard = Keyboard.GetState();
        var tracks = _sample.Tracks;
        for (int i = 0; i < tracks.Count && i < 9; i++)
        {
            if (WasKeyPressed(keyboard, _previousKeyboard, Keys.D1 + i))
                _sample.SelectTrack(i);
        }
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.Space) && tracks.Count > 0)
            _sample.NextTrack();
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.X))
            _sample.ToggleCrossfade();
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.P))
            _sample.TogglePlayPause();
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.S))
            _sample.StopPlayback();

        var pad = GamePad.GetState(PlayerIndex.One);
        if (pad.IsConnected)
        {
            var stickY = pad.ThumbSticks.Left.Y;
            var stickX = pad.ThumbSticks.Left.X;
            if (_sample.SelectedControl == ControlFocus.Volume)
            {
                if (Math.Abs(stickY) > _stickAdjustDeadzone)
                    _sample.SetMasterVolume(_sample.MasterVolume + Math.Sign(stickY) * _stickAdjustRate * dt);
            }
            else if (StickCrossedDeadzone(stickY, _previousStickY, _stickMoveDeadzone))
            {
                _sample.MoveFocus(stickY > 0 ? -1 : 1);
            }
            else if (StickCrossedDeadzone(stickX, _previousStickX, _stickMoveDeadzone))
            {
                _sample.MoveFocus(stickX > 0 ? 1 : -1);
            }
            if (WasButtonPressed(pad, _previousPad, Buttons.DPadUp) ||
                WasButtonPressed(pad, _previousPad, Buttons.DPadLeft))
                _sample.MoveFocus(-1);
            if (WasButtonPressed(pad, _previousPad, Buttons.DPadDown) ||
                WasButtonPressed(pad, _previousPad, Buttons.DPadRight))
                _sample.MoveFocus(1);
            if (WasButtonPressed(pad, _previousPad, Buttons.A))
                _sample.RunFocusAction();
            if (WasButtonPressed(pad, _previousPad, Buttons.B))
                _sample.StopPlayback();
            if (WasButtonPressed(pad, _previousPad, Buttons.X))
                _sample.ToggleCrossfade();
            if (WasButtonPressed(pad, _previousPad, Buttons.Y))
                _sample.TogglePlayPause();
            if (WasButtonPressed(pad, _previousPad, Buttons.LeftShoulder))
                _sample.SelectCrossfadePreset(ControlFocus.Cycle(_sample.CrossfadePresetIndex, _sample.CrossfadePresets.Count, -1));
            if (WasButtonPressed(pad, _previousPad, Buttons.RightShoulder))
                _sample.SelectCrossfadePreset(ControlFocus.Cycle(_sample.CrossfadePresetIndex, _sample.CrossfadePresets.Count, 1));
            if (pad.Triggers.Left > 0.5f && _previousPad.Triggers.Left <= 0.5f)
                _sample.PreviousTrack();
            if (pad.Triggers.Right > 0.5f && _previousPad.Triggers.Right <= 0.5f)
                _sample.NextTrack();
            _previousStickY = stickY;
            _previousStickX = stickX;
        }

        _previousKeyboard = keyboard;
        _previousPad = pad;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(15, 17, 21));
        base.Draw(gameTime);

        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied);
        var left = 24;
        var y = 20;
        DrawText("CROSSFADE - DESKTOP HEAD", left, y, new Color(130, 190, 255));
        y += 36;

        // Track rows (controls 0..2 in the focus model's visual order)
        for (int i = 0; i < _sample.Tracks.Count && i < 3; i++)
        {
            var marker = _sample.SelectedControl == i ? "> " : (_sample.CurrentTrackIndex == i && _sample.HasActiveTrack ? "* " : "  ");
            var color = _sample.CurrentTrackIndex == i && _sample.HasActiveTrack ? new Color(255, 214, 90) : Color.White;
            DrawText($"{marker}{i + 1}. {_sample.Tracks[i]}", left, y, color);
            y += 26;
        }
        y += 10;

        // Transport rows (previous 3, play/pause 4, stop 5, next 6, crossfade 7, volume 8)
        DrawRow(ControlFocus.Previous, "Previous track", y); y += 26;
        DrawRow(ControlFocus.PlayPause, _sample.IsPaused ? "Resume" : _sample.IsPlaying ? "Pause" : "Play", y); y += 26;
        DrawRow(ControlFocus.Stop, "Stop", y); y += 26;
        DrawRow(ControlFocus.Next, "Next track", y); y += 26;
        DrawRow(ControlFocus.Crossfade, _sample.CrossfadeEnabled ? "Crossfade: ON" : "Crossfade: OFF (hard cut)", y); y += 26;
        DrawRow(ControlFocus.Volume, $"Volume: {_sample.MasterVolume * 100f:0}%", y); y += 36;

        // Duration presets (9..12)
        var presets = string.Join("  ", _sample.CrossfadePresets.Select((p, i) =>
            i == _sample.CrossfadePresetIndex ? $"[{p:0}s]" : $"{p:0}s"));
        DrawText((_sample.SelectedControl >= ControlFocus.FirstPreset ? "> " : "  ") + presets, left, y, Color.White);
        y += 36;

        // The transition meter: elapsed vs duration, the from -> to readback, the loop badge
        var status = _sample.IsTransitioning
            ? $"Fading in: {_sample.TransitionToTrack} (from {_sample.TransitionFromTrack ?? "-"}, {_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
            : _sample.HasActiveTrack ? $"Playing: {_sample.CurrentTrackName}  pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss}" : "Stopped";
        if (_sample.ShowRepeatedBadge)
            status += "  [looped]";
        DrawText(status, left, y, new Color(130, 190, 255));
        y += 26;

        // Meter bar
        const int meterWidth = 420;
        _spriteBatch.Draw(_pixel, new Rectangle(left, y, meterWidth, 10), new Color(45, 50, 60));
        _spriteBatch.Draw(_pixel, new Rectangle(left, y, (int)(meterWidth * _sample.TransitionProgress), 10), new Color(130, 190, 255));
        y += 34;

        DrawText("Keys: 1-3 track, Space next, X crossfade, P play/pause, S stop, Esc quit. Pad: stick/D-Pad focus, A activate, B stop, X crossfade, Y play/pause, LB/RB duration, LT/RT track.",
            left, y, new Color(150, 155, 165));
        _spriteBatch.End();
    }

    /// <summary>One focusable row with the pad's highlight marker.</summary>
    private void DrawRow(int control, string text, int y) =>
        DrawText((_sample.SelectedControl == control ? "> " : "  ") + text, 24, y, Color.White);

    /// <summary>BMFont text: layout from the shared core, glyph quads drawn per head.</summary>
    private void DrawText(string text, int x, int y, Color color)
    {
        var layout = BmFontText.Layout(_hudFont, text);
        foreach (var placement in layout.Glyphs)
        {
            if (placement.Glyph.Width < 1 || placement.Glyph.Height < 1)
                continue;
            var destination = new Rectangle(x + placement.X, y + placement.Y, placement.Glyph.Width, placement.Glyph.Height);
            var source = new Rectangle(placement.Glyph.X, placement.Glyph.Y, placement.Glyph.Width, placement.Glyph.Height);
            _spriteBatch!.Draw(_hudFontAtlas, destination, source, color);
        }
    }

    /// <summary>True on the frame the stick pushes past deadzone - one move per push.</summary>
    private static bool StickCrossedDeadzone(float current, float previous, float deadzone) =>
        Math.Abs(current) > deadzone && Math.Abs(previous) <= deadzone;

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);

    private static bool WasButtonPressed(GamePadState cur, GamePadState prev, Buttons button) =>
        cur.IsButtonDown(button) && !prev.IsButtonDown(button);
}
