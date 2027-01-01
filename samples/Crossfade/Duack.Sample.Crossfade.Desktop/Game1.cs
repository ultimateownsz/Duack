using System;
using System.Collections.Generic;
using System.IO;
using Duack;
using Duack.MonoGame;
using Duack.Sample.Crossfade;
using Gum;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Crossfade.Desktop;

public static class Program
{
    public static void Main()
    {
        // The using disposes the game at exit, which tears down the sample's manager
        // (Game.Dispose routes through Dispose(bool), where the sample is disposed).
        using var game = new Game1();
        game.Run();
    }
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
    private static readonly Color CardBg = new(232, 234, 237);
    private static readonly Color PadFocus = new(144, 202, 249);

    private static GumService GumUI => GumService.Default;

    private readonly GraphicsDeviceManager _graphics;
    private CrossfadeSample _sample = null!;
    private NowPlayingToastDraw _toastDraw = null!;
    private KeyboardState _previousKeyboard;

    private readonly System.Collections.Generic.List<Button> _trackButtons = new();
    private Button _playPauseButton = null!;
    private CheckBox _crossfadeCheckBox = null!;
    private readonly System.Collections.Generic.List<Button> _presetButtons = new();
    private readonly FilePlayerSettingsStore _settingsStore = new();
    private ContainerRuntime _restoredTipBackground = null!;
    private TextRuntime _restoredTipText = null!;
    private float _restoredTipSeconds;
    private (float Master, bool Enabled, int Preset) _persistedState;
    private ScrollBar _volumeBar = null!;
    private TextRuntime _volumeValueText = null!;
    private TextRuntime _statusText = null!;
    private RectangleRuntime _meterOut = null!;
    private RectangleRuntime _meterIn = null!;
    private TextRuntime _meterLeftText = null!;
    private TextRuntime _meterRightText = null!;
    private Button _howButton = null!;
    private Button _previousButton = null!;
    private Gum.GueDeriving.RectangleRuntime _focusRing = null!;
    private Button _stopButton = null!;
    private Button _nextButton = null!;
    private GamePadState _previousPad;
    private float _previousStickY;
    private float _previousStickX;
    private float _stickAdjustDeadzone = 0.35f;
    private float _stickMoveDeadzone = 0.5f;
    private float _stickAdjustRate = 0.75f;
    private readonly List<(Gum.GueDeriving.ContainerRuntime Container, Gum.Managers.ChildrenLayout Layout)> _stackedContainers = new();
    private readonly List<(Gum.GueDeriving.ContainerRuntime Card, Gum.GueDeriving.RectangleRuntime Background)> _cardBackgrounds = new();
    private TextRuntime _howText = null!;

    private const float MeterW = 744, MeterH = 20;
    private const float CanvasW = 840, CanvasH = 720;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            // The design canvas is 760x620; EnableZoomToWindow scales it to whatever
            // window the player has, so bigger screens show the same layout, bigger.
            PreferredBackBufferWidth = 1260,
            PreferredBackBufferHeight = 1080,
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

        // Code-only audio scan (#268 follow-up): the same findings `duackcli scan --strict`
        // reports, read straight from the library - no CLI, so a local run explains misfiled
        // audio (a music file in SFX/, a cue resolving to both roles) at startup.
        var scan = ScanReport.FromDirectory(AudioRoot);
        foreach (var warning in scan.Warnings)
            Console.WriteLine("[Sample] audio scan warning: {warning}");
        foreach (var finding in scan.LongSfxWarnings)
            Console.WriteLine("[Sample] audio scan finding: {finding}");
        if (scan.AmbiguityCount > 0)
            Console.WriteLine("[Sample] audio scan: {scan.AmbiguityCount} ambiguous cue(s) - the first file wins");

        var clips = new SoundEffectClipLibrary(library);
        _sample = new CrossfadeSample(library.ToManifest(), new SoundEffectMusicBackend(clips));

        GumUI.Initialize(this, Gum.Forms.DefaultVisualsVersion.Newest);

        // Wire KernSmith explicitly and register the em dash (U+2014) the title uses,
        // before any control bakes its atlas (Gum's font-strategies ordering: the creator
        // first, AddCharacters before the first text render).
        Gum.Wireframe.CustomSetPropertyOnRenderable.InMemoryFontCreator =
            new KernSmith.Gum.KernSmithFontCreator(GraphicsDevice);
        RenderingLibrary.Graphics.Fonts.BmfcSave.AddCharacters("—");

        // Unlike a stock Gum app, input is NOT registered with Gum's Forms layer
        // (UseKeyboardDefaults/UseGamepadDefaults): this head drives the sample's own
        // engine-free focus model - the same one the web head drives - so pad and
        // keyboard actions fire once, and the pad highlight below is the sample's.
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
        // Like the web head: nothing plays at startup. Track 0 stays highlighted as
        // the current track; the first Play click starts it.

        // Player-settings persistence (exp 12, #237): restore before the first SyncUi
        // paints, then say so the same way the web head does - a top-center pill
        // (the audio tooltip's Gum equivalent) rather than a legend-row flash.
        if (_sample.LoadPlayerSettings(_settingsStore))
        {
            ShowTip("Your audio settings were restored - they persist across restarts.", 6f);
        }
        _persistedState = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
    }

    /// <summary>Builds the web page's layout as a container tree: the header, the two
    /// section columns side by side, the status line with its legend dots, the
    /// full-width two-segment meter, the controls legend in the same two columns,
    /// and the expandable "how it works" section. Gum's stack layout owns the
    /// spacing, so no two elements can overlap.</summary>
    private void BuildUi()
    {
        // Root: one invisible stacked container holding every section.
        var root = new ContainerRuntime
        {
            WidthUnits = Gum.DataTypes.DimensionUnitType.RelativeToParent,
            HeightUnits = Gum.DataTypes.DimensionUnitType.RelativeToParent,
            ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack,
            StackSpacing = 10,
        };
        root.AddToRoot();
        _stackedContainers.Add((root, Gum.Managers.ChildrenLayout.TopToBottomStack));

        // ---- Header ----
        var header = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 2 };
        _stackedContainers.Add((header, Gum.Managers.ChildrenLayout.TopToBottomStack));
        root.Children.Add(header);
        AddTextTo(header, "Duack - Crossfade Demo", 0, 0, 22, Ink);
        AddTextTo(header, "Choose a track, then hear Duack blend from the current track into the next one.", 0, 0, 13, Muted);
        AddTextTo(header, "A focused demonstration of playlist control and configurable music transitions for game developers.", 0, 0, 11, Muted);

        // ---- The two section columns, side by side ----
        var columns = new ContainerRuntime
        {
            ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack,
            StackSpacing = 28,
        };
        _stackedContainers.Add((columns, Gum.Managers.ChildrenLayout.LeftToRightStack));
        root.Children.Add(WrapCard(columns, CardBg));

        // Column 1: "1. Choose a track" - the track list stacks vertically, like the page.
        var col1 = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 8 };
        _stackedContainers.Add((col1, Gum.Managers.ChildrenLayout.TopToBottomStack));
        columns.Children.Add(col1);
        AddTextTo(col1, "1. Choose a track", 0, 0, 14, Ink);
        foreach (int i in System.Linq.Enumerable.Range(0, Math.Min(_sample.Tracks.Count, 9)))
        {
            var index = i;
            var button = new Button { Text = $"{_sample.Tracks[i]}    {i + 1}", Width = 260 };
            button.Click += (_, _) => _sample.SelectTrack(index);
            col1.Children.Add(button.Visual);
            _trackButtons.Add(button);
        }

        // Column 2: "2. Play the transition" - every button row loads horizontally.
        var col2 = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 8 };
        _stackedContainers.Add((col2, Gum.Managers.ChildrenLayout.TopToBottomStack));
        columns.Children.Add(col2);
        AddTextTo(col2, "2. Play the transition", 0, 0, 14, Ink);

        var transportRow = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 6 };
        _stackedContainers.Add((transportRow, Gum.Managers.ChildrenLayout.LeftToRightStack));
        col2.Children.Add(transportRow);
        _previousButton = new Button { Text = "|< Previous", Width = 104 };
        _previousButton.Click += (_, _) => _sample.PreviousTrack();
        transportRow.Children.Add(_previousButton.Visual);
        _playPauseButton = new Button { Text = "Play", Width = 92 };
        _playPauseButton.Click += (_, _) => _sample.TogglePlayPause();
        transportRow.Children.Add(_playPauseButton.Visual);
        _stopButton = new Button { Text = "Stop", Width = 70 };
        _stopButton.Click += (_, _) => _sample.StopPlayback();
        transportRow.Children.Add(_stopButton.Visual);
        _nextButton = new Button { Text = "Next >|", Width = 88 };
        _nextButton.Click += (_, _) => _sample.NextTrack();
        transportRow.Children.Add(_nextButton.Visual);

        // Crossfade toggle with the vertical volume slider next to it.
        var crossfadeRow = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 20 };
        _stackedContainers.Add((crossfadeRow, Gum.Managers.ChildrenLayout.LeftToRightStack));
        col2.Children.Add(crossfadeRow);
        _crossfadeCheckBox = new CheckBox { Text = "Crossfade enabled" };
        _crossfadeCheckBox.IsChecked = true;
        _crossfadeCheckBox.Click += (_, _) => _sample.ToggleCrossfade();
        _crossfadeCheckBox.Y = 56;
        crossfadeRow.Children.Add(_crossfadeCheckBox.Visual);

        var volumeColumn = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 4 };
        _stackedContainers.Add((volumeColumn, Gum.Managers.ChildrenLayout.TopToBottomStack));
        crossfadeRow.Children.Add(volumeColumn);
        AddTextTo(volumeColumn, "Master volume", 0, 0, 12, Muted);
        // The Forms Slider is horizontal-only (it never overrides Orientation), so the
        // vertical volume control is a ScrollBar - a ThumbRangeBase with drag semantics -
        // inverted so the thumb near the TOP is loud, like the web slider.
        _volumeBar = new ScrollBar
        {
            Orientation = Orientation.Vertical,
            Minimum = 0,
            Maximum = 100,
            ViewportSize = 18,
            Value = 0,
            Width = 26,
            Height = 130,
        };
        _volumeBar.ValueChanged += (_, _) => _sample.SetMasterVolume((float)((100.0 - _volumeBar.Value) / 100.0));
        volumeColumn.Children.Add(_volumeBar.Visual);
        _volumeValueText = AddTextTo(volumeColumn, "100%", 0, 0, 12, Muted);
        AddTextTo(volumeColumn, "right stick adjusts volume", 0, 0, 10, Muted);

        // Transition duration, horizontally under the crossfade row.
        AddTextTo(col2, "Transition duration:", 0, 0, 12, Muted);
        var presetRow = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 6 };
        _stackedContainers.Add((presetRow, Gum.Managers.ChildrenLayout.LeftToRightStack));
        col2.Children.Add(presetRow);
        foreach (int i in System.Linq.Enumerable.Range(0, _sample.CrossfadePresets.Count))
        {
            var index = i;
            var button = new Button { Text = $"{_sample.CrossfadePresets[i]:0}s", Width = 56 };
            button.Click += (_, _) => _sample.SelectCrossfadePreset(index);
            presetRow.Children.Add(button.Visual);
            _presetButtons.Add(button);
        }

        // ---- Status and legend dots, then the meter across BOTH columns ----
        _statusText = AddTextTo(root, "Stopped", 0, 0, 13, Muted);
        var legendRow = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 6 };
        _stackedContainers.Add((legendRow, Gum.Managers.ChildrenLayout.LeftToRightStack));
        root.Children.Add(legendRow);
        AddSquareTo(legendRow, Green);
        AddTextTo(legendRow, "active", 0, 0, 12, Muted);
        AddSquareTo(legendRow, Orange);
        AddTextTo(legendRow, "Duack transition", 0, 0, 12, Muted);
        // The settings tooltip: top-center, matching the web head's fixed pill. The
        // container is root-level (focus-ring precedent: floats over the layout, never
        // stacks in it) with absolute size; the fill rectangle matches the container's
        // fixed size; the text centers horizontally via the same combo the card sections
        // use (PixelsFromMiddle + Center origin) and sits at a fixed offset from the
        // pill's top. The maintainer's screenshots caught the earlier version drifting
        // to the lower middle with the text offset - the missing piece was XOrigin.
        _restoredTipBackground = new ContainerRuntime
        {
            Width = 460,
            Height = 30,
            WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute,
            HeightUnits = Gum.DataTypes.DimensionUnitType.Absolute,
            X = 0,
            XUnits = Gum.Converters.GeneralUnitType.PixelsFromMiddle,
            XOrigin = RenderingLibrary.Graphics.HorizontalAlignment.Center,
            Y = 8,
            Visible = false,
        };
        _restoredTipBackground.AddToRoot();
        var pillFill = new Gum.GueDeriving.RectangleRuntime
        {
            Width = 460,
            Height = 30,
            IsFilled = true,
            FillColor = Color.FromNonPremultiplied(30, 41, 59, 255),
            StrokeWidth = 0,
            IsAntialiased = false,
        };
        _restoredTipBackground.Children.Add(pillFill);
        _restoredTipText = new TextRuntime
        {
            Text = "",
            FontSize = 12,
            X = 0,
            XUnits = Gum.Converters.GeneralUnitType.PixelsFromMiddle,
            XOrigin = RenderingLibrary.Graphics.HorizontalAlignment.Center,
            Y = 8,
        };
        _restoredTipText.Color = Color.FromNonPremultiplied(74, 222, 128, 255);
        _restoredTipBackground.Children.Add(_restoredTipText);

        var meterStack = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 8 };
        _stackedContainers.Add((meterStack, Gum.Managers.ChildrenLayout.TopToBottomStack));
        root.Children.Add(WrapCard(meterStack, CardBg));
        var meterContainer = new ContainerRuntime { Width = MeterW, Height = MeterH };
        meterStack.Children.Add(meterContainer);
        var meterTrack = new RectangleRuntime
        {
            X = 0, Y = 0, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = MeterTrack, StrokeWidth = 0, IsAntialiased = false,
        };
        meterContainer.Children.Add(meterTrack);
        _meterOut = new RectangleRuntime
        {
            X = 0, Y = 0, Width = 0, Height = MeterH,
            IsFilled = true, FillColor = Orange, StrokeWidth = 0, IsAntialiased = false,
        };
        meterContainer.Children.Add(_meterOut);
        _meterIn = new RectangleRuntime
        {
            X = 0, Y = 0, Width = MeterW, Height = MeterH,
            IsFilled = true, FillColor = Green, StrokeWidth = 0, IsAntialiased = false,
        };
        meterContainer.Children.Add(_meterIn);

        var meterLabels = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 24 };
        _stackedContainers.Add((meterLabels, Gum.Managers.ChildrenLayout.LeftToRightStack));
        meterStack.Children.Add(meterLabels);
        _meterLeftText = AddTextTo(meterLabels, "", 0, 0, 12, Ink);
        _meterRightText = AddTextTo(meterLabels, "steady", 0, 0, 12, Muted);

        // ---- The controls legend, in the same two columns as the sections ----
        var legendColumns = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.LeftToRightStack, StackSpacing = 28 };
        _stackedContainers.Add((legendColumns, Gum.Managers.ChildrenLayout.LeftToRightStack));
        root.Children.Add(legendColumns);
        var keyboardLegend = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 6 };
        _stackedContainers.Add((keyboardLegend, Gum.Managers.ChildrenLayout.TopToBottomStack));
        legendColumns.Children.Add(keyboardLegend);
        AddTextTo(keyboardLegend, "Mouse & keyboard", 0, 0, 13, Ink);
        AddTextTo(keyboardLegend, "1/2/3  track        Space  next track", 0, 0, 12, Muted);
        AddTextTo(keyboardLegend, "X  crossfade on/off   P  play / pause   S  stop", 0, 0, 12, Muted);
        var padLegend = new ContainerRuntime { ChildrenLayout = Gum.Managers.ChildrenLayout.TopToBottomStack, StackSpacing = 6 };
        _stackedContainers.Add((padLegend, Gum.Managers.ChildrenLayout.TopToBottomStack));
        legendColumns.Children.Add(padLegend);
        AddTextTo(padLegend, "Gamepad (any button starts)", 0, 0, 13, Ink);
        AddTextTo(padLegend, "A  activate     B  stop     X  crossfade     Y  play/pause", 0, 0, 12, Muted);
        AddTextTo(padLegend, "LB/RB  duration     LT/RT  previous/next track", 0, 0, 12, Muted);
        AddTextTo(padLegend, "R-Stick  master volume     L-Stick  move the highlight", 0, 0, 12, Muted);

        // ---- The expandable "how it works" section, like the page's <details> ----
        _howButton = new Button { Text = "How the crossfade works", Width = 240 };
        _howButton.Click += (_, _) => _howText.Visible = !_howText.Visible;
        root.Children.Add(_howButton.Visual);
        _howText = new TextRuntime
        {
            Text = "The selected duration is applied by Duack's MusicManager. Desktop can overlap tracks for an equal-power crossfade;\n"
                + "each track is wrapped in its own single-track playlist with Repeat = Track, so the current track keeps looping.\n"
                + "Each restart shows a brief [looped] badge on the meter. Tracks only advance when you pick one.\n"
                + "The sample UI only displays state and sends commands to C# - it does not implement fade timing itself.\n"
                + "Further reading: duack-skills/crossfade and duack-skills/playlists document the full API and sequencing modes.",
            FontSize = 12,
            Visible = false,
        };
        _howText.Color = Muted;
        root.Children.Add(_howText);

        // Layout in Gum is dirty-tracking driven. ChildrenLayout was assigned while each
        // container was still empty, so the packages' stack pass can consider the tree
        // clean and leave every child at 0,0. Re-assigning the mode on the fully
        // populated containers and forcing a layout pass makes the stacking run.
        // Every stacked container (the root excepted) also sizes itself to its children
        // instead of the 150x150 container default: with the fixed default the parent
        // stack places the next section over this one's tail (the meter over the
        // duration row), and a LeftToRightStack starts the second column 150px in,
        // inside the first column's 260px-wide buttons.
        foreach (var (container, layout) in _stackedContainers)
        {
            container.ChildrenLayout = layout;
            if (container != root)
            {
                container.WidthUnits = Gum.DataTypes.DimensionUnitType.RelativeToChildren;
                container.Width = 0;
                container.HeightUnits = Gum.DataTypes.DimensionUnitType.RelativeToChildren;
                container.Height = 0;
            }
            container.UpdateLayout();
        }

        foreach (var (card, background) in _cardBackgrounds)
        {
            background.Width = card.AbsoluteWidth;
            background.Height = card.AbsoluteHeight;
        }

        // Like the web page's centered card: every top-level section centers
        // horizontally in the window instead of hugging the left edge.
        foreach (var child in root.Children)
        {
            child.XUnits = Gum.Converters.GeneralUnitType.PixelsFromMiddle;
            child.XOrigin = RenderingLibrary.Graphics.HorizontalAlignment.Center;
            child.X = 0;
        }
        root.UpdateLayout();

        // The pad's focus ring: drawn last so it sits on top of every section, and
        // positioned in canvas coordinates around whichever control has the focus.
        _focusRing = new RectangleRuntime
        {
            IsFilled = false,
            StrokeColor = PadFocus,
            StrokeWidth = 4,
            IsAntialiased = true,
        };
        _focusRing.AddToRoot();
    }

    /// <summary>The now-playing toast's draw: the committed BMFont atlas over a plain
    /// SpriteBatch - the story heads' HUD route, the one canvas text this sample draws
    /// (everything else is Gum).</summary>
    protected override void LoadContent()
    {
        _toastDraw = new NowPlayingToastDraw(GraphicsDevice);
    }

    /// <summary>Shows the centered settings pill with the given message - the restored
    /// notice and the per-save "Saved" marker are the same tooltip, differing only in
    /// message and dwell, so the player learns one place to look.</summary>
    private void ShowTip(string message, float seconds)
    {
        _restoredTipText.Text = message;
        _restoredTipBackground.Visible = true;
        _restoredTipText.Visible = true;
        _restoredTipSeconds = seconds;
    }

    private static TextRuntime AddTextTo(ContainerRuntime container, string text, float x, float y, int fontSize, Color color)
    {
        var runtime = new TextRuntime { Text = text, X = x, Y = y, FontSize = fontSize };
        runtime.Color = color;
        container.Children.Add(runtime);
        return runtime;
    }

    /// <summary>Wraps a section in a padded card with a filled background, like the web
    /// page's meter box: the grey rectangle is ignored by layout and size so it never
    /// feeds back into the card's size-to-children, and it is synced to the card's
    /// final size after the layout pass.</summary>
    private ContainerRuntime WrapCard(ContainerRuntime content, Color fill)
    {
        var card = new ContainerRuntime
        {
            WidthUnits = Gum.DataTypes.DimensionUnitType.RelativeToChildren,
            Width = 12,
            HeightUnits = Gum.DataTypes.DimensionUnitType.RelativeToChildren,
            Height = 12,
        };
        var background = new RectangleRuntime
        {
            X = 0, Y = 0, Width = 0, Height = 0,
            IsFilled = true, FillColor = fill, StrokeWidth = 0, IsAntialiased = false,
        };
        background.IgnoredByParentLayout = true;
        background.IgnoredByParentSize = true;
        card.Children.Add(background);
        content.X = 12;
        content.Y = 12;
        card.Children.Add(content);
        _cardBackgrounds.Add((card, background));
        return card;
    }

    /// <summary>The visual the pad's focus ring surrounds, following the focus
    /// model's indices: the track rows, the transport buttons, the crossfade
    /// toggle, the volume bar, and the duration presets.</summary>
    private Gum.Wireframe.GraphicalUiElement? FocusedVisual()
    {
        var selected = _sample.SelectedControl;
        if (selected < ControlFocus.Previous)
            return selected < _trackButtons.Count ? _trackButtons[selected].Visual : null;
        var preset = selected - ControlFocus.FirstPreset;
        return selected switch
        {
            ControlFocus.Previous => _previousButton.Visual,
            ControlFocus.PlayPause => _playPauseButton.Visual,
            ControlFocus.Stop => _stopButton.Visual,
            ControlFocus.Next => _nextButton.Visual,
            ControlFocus.Crossfade => _crossfadeCheckBox.Visual,
            ControlFocus.Volume => _volumeBar.Visual,
            _ => preset >= 0 && preset < _presetButtons.Count ? _presetButtons[preset].Visual : null,
        };
    }

    private static void AddSquareTo(ContainerRuntime container, Color color)
    {
        container.Children.Add(new RectangleRuntime
        {
            Width = 10, Height = 10, IsFilled = true, FillColor = color, StrokeWidth = 0, IsAntialiased = false,
        });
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

        // Gamepad, identical to the web head: a visible focus the stick/D-Pad moves and
        // A activates, plus the direct shortcuts (B stop, X crossfade, Y play/pause,
        // LB/RB shorter/longer duration, LT/RT previous/next track). On the volume
        // slider the stick adjusts the volume instead of moving the focus.
        var pad = GamePad.GetState(PlayerIndex.One);
        if (pad.IsConnected)
        {
            var stickY = pad.ThumbSticks.Left.Y;
            var stickX = pad.ThumbSticks.Left.X;
            if (StickCrossedDeadzone(stickY, _previousStickY, _stickMoveDeadzone))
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

            // The right stick owns the volume from anywhere, so the left stick
            // is free to move the focus and the volume is never a trap.
            var rightStickY = pad.ThumbSticks.Right.Y;
            if (Math.Abs(rightStickY) > _stickAdjustDeadzone)
                _sample.SetMasterVolume(_sample.MasterVolume + Math.Sign(rightStickY) * _stickAdjustRate * dt);
        }
        _previousPad = pad;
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

        // Visible persistence (exp 12, #237): any change to the persisted trio - volume,
        // toggle, duration preset; mouse, keyboard or pad alike - saves immediately and
        // flashes "Saved", so the player knows it stuck without opening the settings file.
        var state = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
        if (state != _persistedState)
        {
            _persistedState = state;
            if (_sample.SavePlayerSettings(_settingsStore))
                ShowTip("Saved", 1.5f);
        }
        if (_restoredTipSeconds > 0f)
        {
            _restoredTipSeconds -= dt;
            if (_restoredTipSeconds <= 0f)
            {
                _restoredTipBackground.Visible = false;
                _restoredTipText.Visible = false;
            }
        }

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

        // The status line mirrors the page's TransitionStatus: what the last transport
        // action left the mix in (playing / paused / ready), with the transition text
        // while a crossfade runs.
        string status;
        if (_sample.IsTransitioning)
        {
            status = _sample.TransitionFromTrack is { } from
                ? from == _sample.TransitionToTrack
                    ? $"Restarting: {from} ({_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
                    : $"Transitioning: {from} -> {_sample.TransitionToTrack} ({_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)"
                : $"Fading in: {_sample.TransitionToTrack} ({_sample.TransitionElapsedSeconds:0.0}s / {_sample.TransitionDurationSeconds:0.0}s)";
        }
        else if (_sample.IsPaused)
        {
            status = $"Paused: {_sample.CurrentTrackName} (pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss})";
        }
        else if (_sample.IsPlaying)
        {
            status = $"Now playing: {_sample.CurrentTrackName} (pos {_sample.Position:mm\\:ss} / {_sample.Duration:mm\\:ss})";
        }
        else
        {
            status = $"Ready to play: {_sample.CurrentTrackName}";
        }
        if (_sample.ShowRepeatedBadge)
            status += "  [looped]";
        _statusText.Text = status;

        // The meter: green full when steady; orange (outgoing) yielding to green
        // (incoming) while a transition runs — the web meter's two segments.
        var p = _sample.TransitionProgress;
        if (_sample.IsTransitioning && p < 1f)
        {
            _meterOut.Width = MeterW * (1f - p);
            _meterOut.X = 0;
            _meterIn.Width = MeterW * p;
            _meterIn.X = MeterW * (1f - p);
            _meterLeftText.Text = $"{_sample.TransitionFromTrack} -> {_sample.TransitionToTrack}";
            _meterRightText.Text = "Duack transition";
        }
        else
        {
            _meterOut.Width = 0;
            _meterIn.Width = MeterW;
            _meterIn.X = 0;
            _meterLeftText.Text = _sample.HasActiveTrack ? _sample.CurrentTrackName : "stopped";
            _meterRightText.Text = "steady";
        }

        var focused = FocusedVisual();
        if (focused != null)
        {
            _focusRing.Visible = true;
            _focusRing.X = focused.AbsoluteLeft - 4;
            _focusRing.Y = focused.AbsoluteTop - 4;
            _focusRing.Width = focused.AbsoluteWidth + 8;
            _focusRing.Height = focused.AbsoluteHeight + 8;
        }
        else
        {
            _focusRing.Visible = false;
        }
    }

    /// <summary>True on the frame the stick pushes past deadzone - one move per push,
    /// not one per frame while held.</summary>
    private static bool StickCrossedDeadzone(float current, float previous, float deadzone) =>
        Math.Abs(current) > deadzone && Math.Abs(previous) <= deadzone;

    /// <summary>Tears the sample (and its manager) down with the game.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _sample?.Dispose();
        base.Dispose(disposing);
    }

    private static bool WasButtonPressed(GamePadState cur, GamePadState prev, Buttons button) =>
        cur.IsButtonDown(button) && !prev.IsButtonDown(button);

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(PageBg);
        GumUI.Draw();
        // The now-playing toast, over the Gum UI: the same draw call in all three heads.
        _toastDraw.Draw(_sample.NowPlaying, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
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
