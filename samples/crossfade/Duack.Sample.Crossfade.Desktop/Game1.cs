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
/// [Gum](https://github.com/vchelaru/Gum) Forms UI mirroring the web page — the same
/// light page, the same two section columns ("1. Choose a track", "2. Play the
/// transition"), the green primary transport button, the crossfade checkbox, the
/// volume slider, the duration presets, the status line with the active/transition
/// legend dots, and the two-segment meter (#250). Gum and KernSmith are sample-only
/// dependencies: the library stays code-only (the README's no-UI-tooling rule). The
/// keyboard shortcuts stay for parity with the web head: 1/2/3 tracks, Space next,
/// X crossfade toggle, P play/pause, S stop, Esc quits.
/// </summary>
public class Game1 : Game
{
    // The shared audio tree copied by the csproj (single source of truth with the web head).
    private static readonly string AudioRoot = Path.Combine(AppContext.BaseDirectory, "Content", "Audio");

    // The web page's palette (its stylesheet), so the desktop head reads as the same demo.
    private static readonly Color PageBg = new(248, 250, 252);
    private static readonly Color Ink = new(15, 23, 42);
    private static readonly Color Muted = new(100, 116, 139);
    private static readonly Color Green = new(5, 150, 105);
    private static readonly Color GreenTint = new(236, 253, 245);
    private static readonly Color Orange = new(239, 108, 0);
    private static readonly Color RowBg = new(241, 245, 249);
    private static readonly Color White = new(255, 255, 255);
    private static readonly Color MeterTrack = new(226, 232, 240);

    private static GumService GumUI => GumService.Default;

    private readonly GraphicsDeviceManager _graphics;
    private CrossfadeSample _sample = null!;
    private KeyboardState _previousKeyboard;

    private readonly System.Collections.Generic.List<Button> _trackButtons = new();
    private Button _playPauseButton = null!;
    private CheckBox _crossfadeCheckBox = null!;
    private readonly System.Collections.Generic.List<Button> _presetButtons = new();
    private ScrollBar _volumeBar = null!;
    private TextRuntime _volumeValueText = null!;
    private TextRuntime _statusText = null!;
    private RectangleRuntime _meterOut = null!;
    private RectangleRuntime _meterIn = null!;
    private TextRuntime _meterLeftText = null!;
    private TextRuntime _meterRightText = null!;

    private const float LeftX = 48, RightX = 380, VolumeX = 640, MeterW = 420, MeterH = 20;
    private const float CanvasW = 760, CanvasH = 620;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            // The design canvas is 760x620; EnableZoomToWindow scales it to whatever
            // window the player has, so bigger screens show the same layout, bigger.
            PreferredBackBufferWidth = 1140,
            PreferredBackBufferHeight = 930,
        };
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

        // Wire KernSmith explicitly and register the em dash (U+2014) the title uses,
        // before any control bakes its atlas (Gum's font-strategies ordering: the creator
        // first, AddCharacters before the first text render).
        Gum.Wireframe.CustomSetPropertyOnRenderable.InMemoryFontCreator =
            new KernSmith.Gum.KernSmithFontCreator(GraphicsDevice);
        RenderingLibrary.Graphics.Fonts.BmfcSave.AddCharacters("—");

        GumUI.UseKeyboardDefaults();
        GumUI.UseGamepadDefaults();
        Gum.Wireframe.GraphicalUiElement.CanvasWidth = CanvasW;
        Gum.Wireframe.GraphicalUiElement.CanvasHeight = CanvasH;
        GumUI.EnableZoomToWindow();

        // Restyle before any control is constructed: the active style is read at
        // construction time only (Gum's theming contract), so the green primary and
        // the page's ink/muted text flow into every Forms control's states.
        var colors = Gum.Forms.DefaultVisuals.V3.Styling.ActiveStyle.Colors;
        colors.Primary = Green;
        colors.Accent = Orange;
        colors.TextPrimary = Ink;
        colors.TextMuted = Muted;

        BuildUi();
        _sample.SelectTrack(0);
    }

    /// <summary>Builds the web page's layout: header, the two section columns, the
    /// status line with its legend dots, the meter, and the controls legend.</summary>
    private void BuildUi()
    {
        AddText("Duack — Crossfade Demo", LeftX, 24, 24, Ink);
        AddText("Choose a track, then hear Duack blend from the current track into the next one.", LeftX, 56, 13, Muted);
        AddText("A focused demonstration of playlist control and configurable music transitions for game developers.", LeftX, 76, 11, Muted);

        // Left column: "1. Choose a track" — one button per track, the active one tinted.
        AddText("1. Choose a track", LeftX, 112, 14, Ink);
        var trackPanel = new StackPanel { X = LeftX, Y = 140, Spacing = 8 };
        trackPanel.AddToRoot();
        for (int i = 0; i < _sample.Tracks.Count && i < 9; i++)
        {
            var index = i;
            var button = new Button { Text = $"{_sample.Tracks[i]}    {i + 1}", Width = 260 };
            button.Click += (_, _) => _sample.SelectTrack(index);
            trackPanel.AddChild(button);
            _trackButtons.Add(button);
        }

        // Right column: "2. Play the transition"
        AddText("2. Play the transition", RightX, 112, 14, Ink);
        var transportRow = new StackPanel { X = RightX, Y = 140, Spacing = 6 };
        transportRow.AddToRoot();
        var previous = new Button { Text = "|< Previous", Width = 96 };
        previous.Click += (_, _) => _sample.PreviousTrack();
        transportRow.AddChild(previous);
        _playPauseButton = new Button { Text = "Play", Width = 92 };
        _playPauseButton.Click += (_, _) => _sample.TogglePlayPause();
        transportRow.AddChild(_playPauseButton);
        var stop = new Button { Text = "Stop", Width = 70 };
        stop.Click += (_, _) => _sample.StopPlayback();
        transportRow.AddChild(stop);
        var next = new Button { Text = "Next >|", Width = 88 };
        next.Click += (_, _) => _sample.NextTrack();
        transportRow.AddChild(next);

        // Crossfade checkbox, like the page's toggle chip.
        _crossfadeCheckBox = new CheckBox { Text = "Crossfade enabled" };
        _crossfadeCheckBox.XUnits = Gum.Converters.GeneralUnitType.PixelsFromSmall;
        _crossfadeCheckBox.X = RightX;
        _crossfadeCheckBox.Y = 200;
        _crossfadeCheckBox.IsChecked = true;
        _crossfadeCheckBox.Click += (_, _) => _sample.ToggleCrossfade();
        _crossfadeCheckBox.AddToRoot();

        // Volume: vertical like the page's card. The Forms Slider is horizontal-only
        // (it never overrides Orientation), so this is a vertical ScrollBar - a
        // ThumbRangeBase with drag semantics - with the value inverted so the thumb
        // near the TOP is loud, matching the web slider's direction.
        AddText("Master volume", VolumeX, 112, 12, Muted);
        _volumeBar = new ScrollBar
        {
            Orientation = Orientation.Vertical,
            Minimum = 0,
            Maximum = 100,
            ViewportSize = 18,
            Value = 0,
            Width = 26,
            Height = 150,
        };
        _volumeBar.XUnits = Gum.Converters.GeneralUnitType.PixelsFromSmall;
        _volumeBar.X = VolumeX;
        _volumeBar.Y = 134;
        _volumeBar.ValueChanged += (_, _) => _sample.SetMasterVolume((float)((100.0 - _volumeBar.Value) / 100.0));
        _volumeBar.AddToRoot();
        _volumeValueText = AddText("100%", VolumeX - 4, 296, 12, Muted);

        // Duration presets, the selected one green.
        AddText("Transition duration:", RightX, 300, 12, Muted);
        var presetRow = new StackPanel { X = RightX, Y = 322, Spacing = 6 };
        presetRow.AddToRoot();
        for (int i = 0; i < _sample.CrossfadePresets.Count; i++)
        {
            var index = i;
            var button = new Button { Text = $"{_sample.CrossfadePresets[i]:0}s", Width = 56 };
            button.Click += (_, _) => _sample.SelectCrossfadePreset(index);
            presetRow.AddChild(button);
            _presetButtons.Add(button);
        }

        // Status line with the page's legend dots: green "active", orange "Duack transition".
        _statusText = AddText("Stopped", LeftX, 380, 13, Muted);
        new RectangleRuntime { X = LeftX, Y = 404, Width = 10, Height = 10, IsFilled = true, FillColor = Green, StrokeWidth = 0, IsAntialiased = false }.AddToRoot();
        AddText("active", LeftX + 16, 402, 12, Muted);
        new RectangleRuntime { X = LeftX + 70, Y = 404, Width = 10, Height = 10, IsFilled = true, FillColor = Orange, StrokeWidth = 0, IsAntialiased = false }.AddToRoot();
        AddText("Duack transition", LeftX + 86, 402, 12, Muted);

        // The meter: gray track, green fill (steady) or orange outgoing yielding to
        // green incoming mid-transition, with the page's end labels.
        new RectangleRuntime
        {
            X = LeftX, Y = 430, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = MeterTrack, StrokeWidth = 0, IsAntialiased = false,
        }.AddToRoot();
        _meterOut = new RectangleRuntime
        {
            X = LeftX, Y = 430, Width = 0, Height = MeterH,
            IsFilled = true, FillColor = Orange, StrokeWidth = 0, IsAntialiased = false,
        };
        _meterOut.AddToRoot();
        _meterIn = new RectangleRuntime
        {
            X = LeftX, Y = 430, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = Green, StrokeWidth = 0, IsAntialiased = false,
        };
        _meterIn.AddToRoot();
        _meterLeftText = AddText("", LeftX, 456, 12, Ink);
        _meterRightText = AddText("steady", LeftX + MeterW - 100, 456, 12, Muted);

        // The controls legend, the page's two columns of key → action rows.
        AddText("Click a track to switch through Duack's C# crossfade.", LeftX, 490, 12, Ink);
        AddText("Keyboard", LeftX, 512, 13, Ink);
        AddText("1/2/3  track        Space  next track", LeftX, 532, 12, Muted);
        AddText("X  crossfade on/off P  play / pause   S  stop", LeftX, 550, 12, Muted);
        AddText("Gamepad (any button starts)", LeftX + 260, 512, 13, Ink);
        AddText("A  activate     B  stop     X  crossfade     Y  play/pause", LeftX + 260, 532, 12, Muted);
        AddText("LB/RB  duration     LT/RT  previous/next track", LeftX + 260, 550, 12, Muted);

        AddText("> How Duack handles this transition", LeftX, 578, 12, Green);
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

    /// <summary>Reflects the core's readbacks into the controls each frame: the active
    /// track tint, the play/pause primary, the crossfade checkbox, the preset highlight,
    /// the volume readout, the status line, and the meter's two segments.</summary>
    private void SyncUi()
    {
        for (int i = 0; i < _trackButtons.Count; i++)
        {
            var isCurrent = _sample.CurrentTrackIndex == i && _sample.HasActiveTrack;
            Tint(_trackButtons[i], isCurrent ? GreenTint : RowBg, Ink);
            _trackButtons[i].Text = $"{_sample.Tracks[i]}    {i + 1}";
        }

        _playPauseButton.Text = _sample.IsPaused ? "Resume" : _sample.IsPlaying ? "Pause" : "Play";
        Tint(_playPauseButton, Green, White);

        if (_crossfadeCheckBox.IsChecked != _sample.CrossfadeEnabled)
            _crossfadeCheckBox.IsChecked = _sample.CrossfadeEnabled;

        for (int i = 0; i < _presetButtons.Count; i++)
        {
            var isSelected = i == _sample.CrossfadePresetIndex;
            Tint(_presetButtons[i], isSelected ? Green : RowBg, isSelected ? White : Ink);
            _presetButtons[i].Text = $"{_sample.CrossfadePresets[i]:0}s";
        }
        var barValue = 100.0 - _sample.MasterVolume * 100.0;
        if (Math.Abs(_volumeBar.Value - barValue) > 0.005)
            _volumeBar.Value = barValue;
        _volumeValueText.Text = $"{_sample.MasterVolume * 100f:0}%";

        var status = _sample.IsTransitioning
            ? $"Fading in: {_sample.TransitionToTrack} (from {_sample.TransitionFromTrack ?? "-"}, {_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
            : _sample.HasActiveTrack ? $"Paused: {_sample.CurrentTrackName} (pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss})" : "Stopped";
        if (_sample.ShowRepeatedBadge)
            status += "  [looped]";
        _statusText.Text = status;

        // The meter: green full when steady; orange (outgoing) yielding to green
        // (incoming) while a transition runs — the web meter's two segments.
        var p = _sample.TransitionProgress;
        if (_sample.IsTransitioning && p < 1f)
        {
            _meterOut.Width = MeterW * (1f - p);
            _meterOut.X = LeftX;
            _meterIn.Width = MeterW * p;
            _meterIn.X = LeftX + MeterW * (1f - p);
            _meterLeftText.Text = $"{_sample.TransitionFromTrack} -> {_sample.TransitionToTrack}";
            _meterRightText.Text = "Duack transition";
        }
        else
        {
            _meterOut.Width = 0;
            _meterIn.Width = MeterW;
            _meterIn.X = LeftX;
            _meterLeftText.Text = _sample.HasActiveTrack ? _sample.CurrentTrackName : "stopped";
            _meterRightText.Text = "steady";
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(PageBg);
        GumUI.Draw();
        base.Draw(gameTime);
    }

    /// <summary>The sanctioned per-control restyle: BackgroundColor/ForegroundColor
    /// live on the visual (not the Forms control) and route through UpdateState, so
    /// hover/push states stay derived, not painted (Gum's forms-controls skill).</summary>
    private static void Tint(Button button, Color background, Color foreground)
    {
        var visual = (Gum.Forms.DefaultVisuals.V3.ButtonVisual)button.Visual;
        visual.BackgroundColor = background;
        visual.ForegroundColor = foreground;
    }

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);
}
