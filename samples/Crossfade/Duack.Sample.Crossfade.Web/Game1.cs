using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.IO;
using Duack;
using Duack.Sample.Crossfade;
using Duack.MonoGame.Web;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The MonoGame.Web head of the crossfade sample (exp 17, #297): the sample core wired to
/// MonoGame 3.8.7-preview.1's Web platform (browser-wasm + WebGL2 over the native runtime,
/// no Blazor bootstrap). The music stack is the real <c>Duack.MonoGame.Web</c> adapter package —
/// the framework-free web seams (copied per-adapter, the dogfood's per-adapter-package
/// ruling) plus the <see cref="AudioElementMediaPlayerHost"/> over <c>duack-music.js</c>,
/// the missing music bridge the dogfood named. Input is keyboard (1-9 tracks, Space next,
/// X crossfade, P play/pause, S stop, Escape exit); the gamepad story is deliberately out
/// of the spike's box. Variable time step, like the KNI web head: wall-clock fades on a
/// slow host (#160/#179, and the dogfood's fixed-step fade-compression warning).
/// </summary>
[SupportedOSPlatform("browser")]
public class Game1 : Game, IDisposable
{
    private readonly GraphicsDeviceManager _graphics;

    private CrossfadeSample _sample = null!;
    private NowPlayingToastDraw _toastDraw = null!;
    private readonly WebPlayerSettingsStore _settingsStore = new(new LocalStorageKeyValueStorage());
    private (float Master, bool Enabled, int Preset) _persistedState;
    private float _saveFlashSeconds;
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _previousStickY;
    private float _previousStickX;
    private float _stickAdjustDeadzone = 0.35f;
    private float _stickMoveDeadzone = 0.5f;
    private float _stickAdjustRate = 0.75f;

    /// <summary>True for ~1.5 s after any save - the page's transient "Saved" pill.</summary>
    public bool ShowSaveFlash => _saveFlashSeconds > 0f;

    public CrossfadeSample Sample => _sample;

    public IReadOnlyList<string> Tracks => _sample.Tracks;
    public int CurrentTrackIndex => _sample.CurrentTrackIndex;
    public bool CrossfadeEnabled => _sample.CrossfadeEnabled;
    public int CrossfadePresetIndex => _sample.CrossfadePresetIndex;
    public IReadOnlyList<float> CrossfadePresets => _sample.CrossfadePresets;
    public bool IsPlaying => _sample.IsPlaying;
    public bool IsPaused => _sample.IsPaused;
    public TimeSpan Position => _sample.Position;
    public TimeSpan Duration => _sample.Duration;
    public bool HasActiveTrack => _sample.HasActiveTrack;
    public string CurrentTrackName => _sample.CurrentTrackName;
    public bool IsTransitioning => _sample.IsTransitioning;
    public float TransitionProgress => _sample.TransitionProgress;

    // The card's buttons land on the same command surface the input translation uses
    // (the KNI head's shape, verbatim).
    public void SelectTrack(int index) => _sample.SelectTrack(index);
    public void NextTrack() => _sample.NextTrack();
    public void PreviousTrack() => _sample.PreviousTrack();
    public void TogglePlayPause() => _sample.TogglePlayPause();
    public void StopPlayback() => _sample.StopPlayback();
    public void ToggleCrossfade() => _sample.ToggleCrossfade();
    public void SelectCrossfadePreset(int index) => _sample.SelectCrossfadePreset(index);
    public void SetMasterVolume(float volume) => _sample.SetMasterVolume(volume);

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        HeadUi.Attach(this);
    }

    protected override void Initialize()
    {
        base.Initialize();

        AudioLibraryManifest manifest;
        try
        {
            Stream? stream = null;
            var failures = new List<string>();
            foreach (var p in new[] { "Audio/audio-manifest.json", "Content/Audio/audio-manifest.json" })
            {
                try { stream = TitleContainer.OpenStream(p); break; }
                catch (Exception ex) { failures.Add($"{p}: {ex.Message}"); }
            }
            if (stream == null)
            {
                var detail = string.Join(" | ", failures);
                HeadStatus.Report($"audio-manifest.json NOT FOUND — tried: {detail}", isError: true);
                throw new FileNotFoundException("audio-manifest.json not found");
            }
            using (stream)
            using (var reader = new StreamReader(stream))
                manifest = AudioLibraryManifestJson.Deserialize(reader.ReadToEnd());
        }
        catch (FileNotFoundException)
        {
            // Already reported page-visibly above; keep the sample alive with an empty
            // library so the host paints and the failure stays diagnosable on the page.
            manifest = new AudioLibraryManifest { Sfx = new List<string>(), Tracks = new List<string>() };
        }
        HeadStatus.Report($"audio manifest loaded: {manifest.Tracks.Count} tracks, {manifest.Sfx.Count} sfx cues.");

        var host = new AudioElementMediaPlayerHost();
        var backend = new MediaPlayerMusicBackend(host, contentRoot: "Content/Audio/Tracks", extension: ".ogg");
        _sample = new CrossfadeSample(manifest, backend);
        HeadUi.Init(this);

        if (_sample.LoadPlayerSettings(_settingsStore))
        {
            HeadStatus.Report("player settings restored from localStorage (key duack:playerAudioSettings).");
            HeadUi.ReportRestored();
        }
        _persistedState = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
    }

    protected override void LoadContent()
    {
        // The now-playing toast's draw: the committed BMFont atlas over a plain
        // SpriteBatch - the story heads' HUD route, the only canvas text this head draws
        // (the card is the page's DOM). Same call in all three heads.
        _toastDraw = new NowPlayingToastDraw(GraphicsDevice);
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();
        _sample.Update(dt);
        HeadUi.Push(this);

        // Visible persistence (exp 12, #237), the KNI head's block verbatim: any change
        // to the persisted trio - volume, toggle, duration preset; card, keys or pad
        // alike - saves immediately and shows the transient Saved pill.
        var state = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
        if (state != _persistedState)
        {
            _persistedState = state;
            if (_sample.SavePlayerSettings(_settingsStore))
                _saveFlashSeconds = 1.5f;
        }
        if (_saveFlashSeconds > 0f)
            _saveFlashSeconds -= dt;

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

        // Gamepad: the KNI head's focus model verbatim (ControlFocus is the sample's
        // engine-free core). The MonoGame.Web preview ships no browser-gamepad module -
        // SDL2 may still deliver pads through the native runtime; if GetState never
        // connects, this block is inert and the card + keyboard carry the demo.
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

        _previousKeyboard = keyboard;
        _previousPad = pad;
        base.Update(gameTime);
    }

    /// <summary>True on the frame the stick pushes past deadzone - one move per push,
    /// not one per frame while held.</summary>
    private static bool StickCrossedDeadzone(float current, float previous, float deadzone) =>
        Math.Abs(current) > deadzone && Math.Abs(previous) <= deadzone;

    private static bool WasButtonPressed(GamePadState cur, GamePadState prev, Buttons button) =>
        cur.IsButtonDown(button) && !prev.IsButtonDown(button);

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(15, 17, 21));
        // The now-playing toast, on the canvas behind the page's card: visible in the
        // corners the card does not cover. The same draw call in all three heads.
        _toastDraw.Draw(_sample.NowPlaying, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
        base.Draw(gameTime);
    }

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);

    /// <summary>Tears the sample (and its manager) down with the game.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _sample?.Dispose();
            HeadUi.Detach(this);
        }
        base.Dispose(disposing);
    }
}
