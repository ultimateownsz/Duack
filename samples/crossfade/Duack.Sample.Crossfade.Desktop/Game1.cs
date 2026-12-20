using System;
using System.IO;
using Duack;
using Duack.MonoGame;
using Gum;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;

namespace Duack.Sample.Crossfade.Desktop;

public static class Program
{
    public static void Main() => new Game1().Run();
}

/// <summary>
/// The desktop head of the crossfade sample: the shared engine-free
/// <see cref="CrossfadeSample"/> core over MonoGame DesktopGL adapters, with a
/// [Gum](https://github.com/vchelaru/Gum) Forms UI mirroring the web page — track buttons,
/// transport buttons, a crossfade toggle, a volume slider, and duration presets, all
/// clickable, with Gum's own keyboard and gamepad defaults driving them (#250). Gum is a
/// sample-only dependency: the library stays code-only (the README's no-UI-tooling rule),
/// and the skill's stance is unchanged. The keyboard shortcuts stay for parity with the
/// web head: 1/2/3 tracks, Space next, X crossfade toggle, P play/pause, S stop, Esc quits.
/// </summary>
public class Game1 : Microsoft.Xna.Framework.Game
{
    // The shared audio tree copied by the csproj (single source of truth with the web head).
    private static readonly string AudioRoot = Path.Combine(AppContext.BaseDirectory, "Content", "Audio");

    private static GumService GumUI => GumService.Default;

    private readonly GraphicsDeviceManager _graphics;
    private CrossfadeSample _sample = null!;
    private Microsoft.Xna.Framework.Input.KeyboardState _previousKeyboard;

    private readonly System.Collections.Generic.List<Button> _trackButtons = new();
    private Button _playPauseButton = null!;
    private Button _crossfadeButton = null!;
    private readonly System.Collections.Generic.List<Button> _presetButtons = new();
    private Slider _volumeSlider = null!;
    private TextRuntime _statusText = null!;
    private RectangleRuntime _meterTrack = null!;
    private RectangleRuntime _meterFill = null!;
    private const float MeterWidth = 420f;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        base.Initialize();

        var library = AudioLibrary.ScanDirectory(AudioRoot);
        Console.WriteLine($"[Sample] discovered sfx: [{string.Join(", ", library.Sfx)}]");
        Console.WriteLine($"[Sample] discovered tracks: [{string.Join(", ", library.Tracks)}]");

        var clips = new SoundEffectClipLibrary(library);
        _sample = new CrossfadeSample(library.ToManifest(), new SoundEffectMusicBackend(clips));

        GumUI.Initialize(this, Gum.Forms.DefaultVisualsVersion.Newest);
        GumUI.UseKeyboardDefaults();
        GumUI.UseGamepadDefaults();
        GumUI.EnableZoomToWindow();
        BuildUi();

        _sample.SelectTrack(0);
    }

    /// <summary>Builds the page-mirroring UI: track column left, transport and presets
    /// right, status and transition meter across the bottom.</summary>
    private void BuildUi()
    {
        // Left column: one button per track, the same 1/2/3 addressing the web page has.
        var trackPanel = new StackPanel { X = 24, Y = 24, Spacing = 6 };
        trackPanel.AddToRoot();
        for (int i = 0; i < _sample.Tracks.Count && i < 9; i++)
        {
            var index = i;
            var button = new Button { Text = $"{i + 1}. {_sample.Tracks[i]}", Width = 170 };
            button.Click += (_, _) => _sample.SelectTrack(index);
            trackPanel.AddChild(button);
            _trackButtons.Add(button);
        }

        // Right column: transport, crossfade toggle, volume, duration presets.
        var controlPanel = new StackPanel { X = 230, Y = 24, Spacing = 6 };
        controlPanel.AddToRoot();

        var transportRow = new StackPanel { Spacing = 6 };
        controlPanel.AddChild(transportRow);
        var previous = new Button { Text = "|< Prev", Width = 80 };
        previous.Click += (_, _) => _sample.PreviousTrack();
        transportRow.AddChild(previous);
        _playPauseButton = new Button { Text = "Play", Width = 90 };
        _playPauseButton.Click += (_, _) => _sample.TogglePlayPause();
        transportRow.AddChild(_playPauseButton);
        var stop = new Button { Text = "Stop", Width = 70 };
        stop.Click += (_, _) => _sample.StopPlayback();
        transportRow.AddChild(stop);
        var next = new Button { Text = "Next >|", Width = 80 };
        next.Click += (_, _) => _sample.NextTrack();
        transportRow.AddChild(next);

        _crossfadeButton = new Button { Text = "Crossfade: ON", Width = 170 };
        _crossfadeButton.Click += (_, _) => _sample.ToggleCrossfade();
        controlPanel.AddChild(_crossfadeButton);

        var volumeRow = new StackPanel { Spacing = 6 };
        controlPanel.AddChild(volumeRow);
        volumeRow.AddChild(new TextRuntime { Text = "Master volume", FontSize = 16 });
        _volumeSlider = new Slider { Minimum = 0, Maximum = 100, Value = 100, Width = 170 };
        _volumeSlider.ValueChanged += (_, _) => _sample.SetMasterVolume((float)(_volumeSlider.Value / 100.0));
        volumeRow.AddChild(_volumeSlider);

        var presetRow = new StackPanel { Spacing = 6 };
        controlPanel.AddChild(presetRow);
        for (int i = 0; i < _sample.CrossfadePresets.Count; i++)
        {
            var index = i;
            var button = new Button { Text = $"{_sample.CrossfadePresets[i]:0}s", Width = 50 };
            button.Click += (_, _) => _sample.SelectCrossfadePreset(index);
            presetRow.AddChild(button);
            _presetButtons.Add(button);
        }

        // Bottom: the status line and the transition meter (elapsed vs duration, the
        // from -> to readback, the loop badge) — the same readbacks the web meter uses.
        _statusText = new TextRuntime { X = 24, Y = 320, FontSize = 18 };
        _statusText.AddToRoot();
        _meterTrack = new RectangleRuntime
        {
            X = 24, Y = 350, Width = MeterWidth, Height = 10,
            IsFilled = true, FillColor = new Microsoft.Xna.Framework.Color(45, 50, 60),
            StrokeWidth = 0, IsAntialiased = false,
        };
        _meterTrack.AddToRoot();
        _meterFill = new RectangleRuntime
        {
            X = 24, Y = 350, Width = 0, Height = 10,
            IsFilled = true, FillColor = new Microsoft.Xna.Framework.Color(130, 190, 255),
            StrokeWidth = 0, IsAntialiased = false,
        };
        _meterFill.AddToRoot();
    }

    protected override void Update(Microsoft.Xna.Framework.GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        GumUI.Update(gameTime);
        _sample.Update(dt);

        // Keyboard shortcuts for parity with the web head; the UI itself is driven by
        // Gum's mouse/keyboard/gamepad defaults.
        var keyboard = Microsoft.Xna.Framework.Input.Keyboard.GetState();
        if (keyboard.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape)) Exit();
        var tracks = _sample.Tracks;
        for (int i = 0; i < tracks.Count && i < 9; i++)
        {
            if (WasKeyPressed(keyboard, _previousKeyboard, Microsoft.Xna.Framework.Input.Keys.D1 + i))
                _sample.SelectTrack(i);
        }
        if (WasKeyPressed(keyboard, _previousKeyboard, Microsoft.Xna.Framework.Input.Keys.Space) && tracks.Count > 0)
            _sample.NextTrack();
        if (WasKeyPressed(keyboard, _previousKeyboard, Microsoft.Xna.Framework.Input.Keys.X))
            _sample.ToggleCrossfade();
        if (WasKeyPressed(keyboard, _previousKeyboard, Microsoft.Xna.Framework.Input.Keys.P))
            _sample.TogglePlayPause();
        if (WasKeyPressed(keyboard, _previousKeyboard, Microsoft.Xna.Framework.Input.Keys.S))
            _sample.StopPlayback();
        _previousKeyboard = keyboard;

        SyncUi();
        base.Update(gameTime);
    }

    /// <summary>Reflects the core's readbacks into the controls each frame: the play/pause
    /// label, the crossfade toggle, the current-track and preset highlights, the status
    /// line, and the meter fill.</summary>
    private void SyncUi()
    {
        for (int i = 0; i < _trackButtons.Count; i++)
        {
            var isCurrent = _sample.CurrentTrackIndex == i && _sample.HasActiveTrack;
            var text = $"{i + 1}. {_sample.Tracks[i]}";
            _trackButtons[i].Text = isCurrent ? "> " + text : text;
        }

        _playPauseButton.Text = _sample.IsPaused ? "Resume" : _sample.IsPlaying ? "Pause" : "Play";
        _crossfadeButton.Text = _sample.CrossfadeEnabled ? "Crossfade: ON" : "Crossfade: OFF";
        for (int i = 0; i < _presetButtons.Count; i++)
            _presetButtons[i].Text = i == _sample.CrossfadePresetIndex
                ? $"[{_sample.CrossfadePresets[i]:0}s]"
                : $"{_sample.CrossfadePresets[i]:0}s";

        var status = _sample.IsTransitioning
            ? $"Fading in: {_sample.TransitionToTrack} (from {_sample.TransitionFromTrack ?? "-"}, {_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
            : _sample.HasActiveTrack ? $"Playing: {_sample.CurrentTrackName}  pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss}" : "Stopped";
        if (_sample.ShowRepeatedBadge)
            status += "  [looped]";
        _statusText.Text = status;

        _meterFill.Width = MeterWidth * _sample.TransitionProgress;
    }

    protected override void Draw(Microsoft.Xna.Framework.GameTime gameTime)
    {
        GraphicsDevice.Clear(new Microsoft.Xna.Framework.Color(15, 17, 21));
        GumUI.Draw();
        base.Draw(gameTime);
    }

    private static bool WasKeyPressed(Microsoft.Xna.Framework.Input.KeyboardState cur, Microsoft.Xna.Framework.Input.KeyboardState prev, Microsoft.Xna.Framework.Input.Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);
}
