using System;
using System.IO;
using Duack;
using Duack.MonoGame;
using Gum;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Crossfade.Desktop;

public static class Program
{
    public static void Main() => new Game1().Run();
}

/// <summary>
/// The desktop head of the crossfade sample: the shared engine-free
/// <see cref="CrossfadeSample"/> core over MonoGame DesktopGL adapters, with a
/// [Gum](https://github.com/vchelaru/Gum) Forms UI mimicking the web page's card — the
/// same white card on a black canvas, the same section flow ("1. Choose a track",
/// "2. Play the transition"), the same green primary / orange transition palette, the
/// two-segment meter, and the same controls: track buttons, transport, crossfade
/// toggle, volume slider, duration presets (#250). Gum and KernSmith are sample-only
/// dependencies: the library stays code-only (the README's no-UI-tooling rule). The
/// keyboard shortcuts stay for parity with the web head: 1/2/3 tracks, Space next,
/// X crossfade toggle, P play/pause, S stop, Esc quits.
/// </summary>
public class Game1 : Game
{
    // The shared audio tree copied by the csproj (single source of truth with the web head).
    private static readonly string AudioRoot = Path.Combine(AppContext.BaseDirectory, "Content", "Audio");

    // The web page's palette (Index.razor's card styles), so the desktop head reads as
    // the same demo: dark text on a white card, gray secondary, green primary, orange
    // transition, the meter's gray track.
    private static readonly Color Ink = new(26, 26, 26);
    private static readonly Color Muted = new(95, 99, 104);
    private static readonly Color Green = new(46, 125, 50);
    private static readonly Color Orange = new(239, 108, 0);
    private static readonly Color MeterGray = new(201, 205, 211);
    private static readonly Color CardBorder = new(208, 211, 217);
    private static readonly Color CardWhite = new(255, 255, 255);

    private static GumService GumUI => GumService.Default;

    private readonly GraphicsDeviceManager _graphics;
    private CrossfadeSample _sample = null!;
    private KeyboardState _previousKeyboard;

    private readonly System.Collections.Generic.List<Button> _trackButtons = new();
    private Button _playPauseButton = null!;
    private Button _crossfadeButton = null!;
    private readonly System.Collections.Generic.List<Button> _presetButtons = new();
    private Slider _volumeSlider = null!;
    private TextRuntime _volumeValueText = null!;
    private TextRuntime _statusText = null!;
    private RectangleRuntime _meterOut = null!;
    private RectangleRuntime _meterIn = null!;
    private TextRuntime _meterLabelText = null!;

    private const float CardX = 40, CardY = 20, CardW = 720, CardH = 560;
    private const float MeterX = 64, MeterY = 470, MeterW = 420, MeterH = 24;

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

    /// <summary>Builds the web page's card: title and lead, the two section columns,
    /// the status line, and the two-segment transition meter.</summary>
    private void BuildUi()
    {
        // The card: a border rectangle with the white card on top, like the page's
        // bordered white card over the black canvas.
        new RectangleRuntime
        {
            X = CardX - 1, Y = CardY - 1, Width = CardW + 2, Height = CardH + 2,
            IsFilled = true, FillColor = CardBorder, StrokeWidth = 0, IsAntialiased = false,
        }.AddToRoot();
        new RectangleRuntime
        {
            X = CardX, Y = CardY, Width = CardW, Height = CardH,
            IsFilled = true, FillColor = CardWhite, StrokeWidth = 0, IsAntialiased = false,
        }.AddToRoot();

        AddText("Duack — Crossfade Demo", 64, 36, 24, Ink);
        AddText("Choose a track, then hear Duack blend from the current track into the next one.", 64, 66, 14, Muted);

        // Left column: "1. Choose a track"
        AddText("1. Choose a track", 64, 108, 16, Ink);
        var trackPanel = new StackPanel { X = 64, Y = 138, Spacing = 8 };
        trackPanel.AddToRoot();
        for (int i = 0; i < _sample.Tracks.Count && i < 9; i++)
        {
            var index = i;
            var button = new Button { Text = $"{_sample.Tracks[i]}   {i + 1}", Width = 250 };
            button.Click += (_, _) => _sample.SelectTrack(index);
            trackPanel.AddChild(button);
            _trackButtons.Add(button);
        }

        // Right column: "2. Play the transition"
        AddText("2. Play the transition", 340, 108, 16, Ink);
        var rightPanel = new StackPanel { X = 340, Y = 138, Spacing = 8 };
        rightPanel.AddToRoot();

        var transportRow = new StackPanel { Spacing = 6 };
        rightPanel.AddChild(transportRow);
        var previous = new Button { Text = "|< Prev", Width = 82 };
        previous.Click += (_, _) => _sample.PreviousTrack();
        transportRow.AddChild(previous);
        _playPauseButton = new Button { Text = "Play", Width = 104 };
        _playPauseButton.Click += (_, _) => _sample.TogglePlayPause();
        transportRow.AddChild(_playPauseButton);
        var stop = new Button { Text = "Stop", Width = 76 };
        stop.Click += (_, _) => _sample.StopPlayback();
        transportRow.AddChild(stop);
        var next = new Button { Text = "Next >|", Width = 82 };
        next.Click += (_, _) => _sample.NextTrack();
        transportRow.AddChild(next);

        _crossfadeButton = new Button { Text = "Crossfade enabled", Width = 250 };
        _crossfadeButton.Click += (_, _) => _sample.ToggleCrossfade();
        rightPanel.AddChild(_crossfadeButton);

        var volumeRow = new StackPanel { Spacing = 6 };
        rightPanel.AddChild(volumeRow);
        _volumeValueText = new TextRuntime { Text = "Volume 100%", FontSize = 14 };
        _volumeValueText.Color = Muted;
        volumeRow.AddChild(_volumeValueText);
        _volumeSlider = new Slider { Minimum = 0, Maximum = 100, Value = 100, Width = 250 };
        _volumeSlider.ValueChanged += (_, _) => _sample.SetMasterVolume((float)(_volumeSlider.Value / 100.0));
        volumeRow.AddChild(_volumeSlider);

        var presetRow = new StackPanel { Spacing = 6 };
        rightPanel.AddChild(presetRow);
        AddText("Transition duration:", 340, 300, 14, Muted);
        for (int i = 0; i < _sample.CrossfadePresets.Count; i++)
        {
            var index = i;
            var button = new Button { Text = $"{_sample.CrossfadePresets[i]:0}s", Width = 56 };
            button.Click += (_, _) => _sample.SelectCrossfadePreset(index);
            presetRow.AddChild(button);
            _presetButtons.Add(button);
        }

        // The status line and the two-segment meter (orange outgoing, green incoming —
        // the same readbacks the web meter shows).
        _statusText = AddText("Stopped", 64, 400, 14, Muted);
        new RectangleRuntime
        {
            X = MeterX, Y = MeterY, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = MeterGray, StrokeWidth = 0, IsAntialiased = false,
        }.AddToRoot();
        _meterOut = new RectangleRuntime
        {
            X = MeterX, Y = MeterY, Width = 0, Height = MeterH,
            IsFilled = true, FillColor = Orange, StrokeWidth = 0, IsAntialiased = false,
        };
        _meterOut.AddToRoot();
        _meterIn = new RectangleRuntime
        {
            X = MeterX, Y = MeterY, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = Green, StrokeWidth = 0, IsAntialiased = false,
        };
        _meterIn.AddToRoot();
        _meterLabelText = AddText("transition", MeterX, MeterY + 30, 12, Muted);

        AddText("Keys: 1-3 track, Space next, X crossfade, P play/pause, S stop, Esc quit. Mouse, keyboard and gamepad all drive the controls.",
            64, 530, 12, Muted);
    }

    private static TextRuntime AddText(string text, float x, float y, int fontSize, Color color)
    {
        var runtime = new TextRuntime { Text = text, X = x, Y = y, FontSize = fontSize };
        runtime.Color = color;
        runtime.AddToRoot();
        return runtime;
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        GumUI.Update(gameTime);
        _sample.Update(dt);

        // Keyboard shortcuts for parity with the web head; the UI itself is driven by
        // Gum's mouse/keyboard/gamepad defaults.
        var keyboard = Keyboard.GetState();
        if (keyboard.IsKeyDown(Keys.Escape)) Exit();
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
        _previousKeyboard = keyboard;

        SyncUi();
        base.Update(gameTime);
    }

    /// <summary>Reflects the core's readbacks into the controls each frame: the play/pause
    /// label, the crossfade toggle, the current-track and preset highlights, the status
    /// line, the volume readout, and the meter's two segments.</summary>
    private void SyncUi()
    {
        for (int i = 0; i < _trackButtons.Count; i++)
        {
            var isCurrent = _sample.CurrentTrackIndex == i && _sample.HasActiveTrack;
            _trackButtons[i].Text = isCurrent
                ? $"> {_sample.Tracks[i]}   {i + 1}"
                : $"{_sample.Tracks[i]}   {i + 1}";
        }

        _playPauseButton.Text = _sample.IsPaused ? "Resume" : _sample.IsPlaying ? "Pause" : "Play";
        _crossfadeButton.Text = _sample.CrossfadeEnabled ? "Crossfade enabled" : "Crossfade disabled";
        for (int i = 0; i < _presetButtons.Count; i++)
            _presetButtons[i].Text = i == _sample.CrossfadePresetIndex
                ? $"[{_sample.CrossfadePresets[i]:0}s]"
                : $"{_sample.CrossfadePresets[i]:0}s";
        _volumeValueText.Text = $"Volume {_sample.MasterVolume * 100f:0}%";

        var status = _sample.IsTransitioning
            ? $"Fading in: {_sample.TransitionToTrack} (from {_sample.TransitionFromTrack ?? "-"}, {_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
            : _sample.HasActiveTrack ? $"Playing: {_sample.CurrentTrackName}  pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss}" : "Stopped";
        if (_sample.ShowRepeatedBadge)
            status += "  [looped]";
        _statusText.Text = status;

        // The meter: green full when steady, orange (outgoing) yielding to green
        // (incoming) while a transition runs — the web meter's two segments.
        var p = _sample.TransitionProgress;
        if (_sample.IsTransitioning && p < 1f)
        {
            _meterOut.Width = MeterW * (1f - p);
            _meterOut.X = MeterX;
            _meterIn.Width = MeterW * p;
            _meterIn.X = MeterX + MeterW * (1f - p);
            _meterLabelText.Text = $"transition: {_sample.TransitionFromTrack} -> {_sample.TransitionToTrack}";
        }
        else
        {
            _meterOut.Width = 0;
            _meterIn.Width = MeterW;
            _meterIn.X = MeterX;
            _meterLabelText.Text = _sample.HasActiveTrack ? $"playing: {_sample.CurrentTrackName}" : "stopped";
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        GumUI.Draw();
        base.Draw(gameTime);
    }

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);
}
