using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Versioning;
using Duack;
using Duack.KNI;
using Duack.Sample.Crossfade;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The web head of the crossfade sample: KNI wiring only — input translation, the
/// manifest load, the platform backend, and the draw clear. Every piece of behavior
/// (tracks, presets, transport, focus actions, badge) lives in the engine-free
/// <see cref="CrossfadeSample"/> core the heads share (exp 15, #240).
/// Keys 1/2/3 switch tracks (crossfading), X toggles crossfade on/off, Space plays
/// the next track. A gamepad drives a visible focus: the left stick or D-Pad moves
/// the highlight and A activates (on the volume slider the stick adjusts instead),
/// with shortcuts that work without moving it: B stop, X crossfade, Y play/pause,
/// LB/RB crossfade duration, LT/RT previous/next track. Any pad button starts the
/// boot screen - pads present at boot ride the page's gamepadconnected re-dispatch
/// (index.html), which the platform's late-attached listener needs (#160 evidence).
/// </summary>
[SupportedOSPlatform("browser")]
public class Game1 : Game, IDisposable
{
    // No explicit input-factory registration: the framework self-discovers the
    // platform's ConcreteInputFactory at boot (a reflection resolve by qualified
    // name, the ILLink descriptor keeping it through WASM trimming). The framework
    // is dual-path - it carries the explicit-registration path too - and which path
    // wins at boot is environment-dependent: the discovery failing ("InputFactory
    // not found", input unrouted) was observed on this very pin in #160's spike.
    // So the input verdict here (keyboard and pad, unregistered) stays a human
    // browser run (#363).

    private readonly GraphicsDeviceManager _graphics;

    private CrossfadeSample _sample = null!;
    private NowPlayingToastDraw _toastDraw = null!;
    private readonly WebPlayerSettingsStore _settingsStore = new(new LocalStorageKeyValueStorage());
    private (float Master, bool Enabled, int Preset) _persistedState;
    private float _saveFlashSeconds;

    /// <summary>True from boot when a stored payload was restored - the page's persistent
    /// "your settings were restored" line (visible persistence, exp 12 #237).</summary>
    public bool SettingsRestored { get; private set; }

    /// <summary>True for ~1.5 s after any save - the page's transient "Saved" pill.</summary>
    public bool ShowSaveFlash => _saveFlashSeconds > 0f;
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _previousStickY;
    private float _previousStickX;
    private float _stickAdjustDeadzone = 0.35f;
    private float _stickMoveDeadzone = 0.5f;
    private float _stickAdjustRate = 0.75f;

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
    public int SelectedControl => _sample.SelectedControl;
    public float MasterVolume => _sample.MasterVolume;
    public bool ShowRepeatedBadge => _sample.ShowRepeatedBadge;
    public bool HasActiveTrack => _sample.HasActiveTrack;
    public string CurrentTrackName => _sample.CurrentTrackName;
    public bool IsTransitioning => _sample.IsTransitioning;
    public float TransitionProgress => _sample.TransitionProgress;
    public float TransitionElapsedSeconds => _sample.TransitionElapsedSeconds;
    public float TransitionDurationSeconds => _sample.TransitionDurationSeconds;
    public string? TransitionFromTrack => _sample.TransitionFromTrack;
    public string? TransitionToTrack => _sample.TransitionToTrack;

    // The page's buttons land on the same command surface the input translation uses.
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

        // The Blazor host ticks Game.Tick() from requestAnimationFrame. KNI's
        // fixed step drains a slow tick into up to 29 catch-up updates of
        // TargetElapsedTime each (GameStrategy.Tick), so a browser that
        // delivers rAF at ~5fps (Edge under WASM interpretation) runs the sim
        // 8-16x faster than wall-clock and the 4s crossfade compresses to ~1s
        // of erratic bursts - the meter's flicker. Variable step makes exactly
        // one update per tick with the real elapsed time (capped by
        // MaxElapsedTime), so sim time always equals real time and the fade
        // durations stay wall-clock accurate on every browser (#160/#179).
        IsFixedTimeStep = false;
    }

    protected override void Initialize()
    {
        base.Initialize();

        AudioLibraryManifest manifest;
        try
        {
            Stream? stream = null;
            foreach (var p in new[] { "Audio/audio-manifest.json", "Content/Audio/audio-manifest.json" })
            {
                try { stream = TitleContainer.OpenStream(p); break; } catch { }
            }
            if (stream == null) throw new FileNotFoundException("audio-manifest.json not found");
            using (stream)
            using (var reader = new StreamReader(stream))
                manifest = AudioLibraryManifestJson.Deserialize(reader.ReadToEnd());
        }
        catch
        {
            manifest = new AudioLibraryManifest { Sfx = new System.Collections.Generic.List<string>(), Tracks = new System.Collections.Generic.List<string>() };
        }

        var backend = new MediaPlayerMusicBackend(new AudioElementMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg");
        _sample = new CrossfadeSample(manifest, backend);

        // Restore before the first update paints, and tell the page so it can tell the
        // player: persistence they can see without opening devtools.
        SettingsRestored = _sample.LoadPlayerSettings(_settingsStore);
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

        // Visible persistence (exp 12, #237): any change to the persisted trio - volume,
        // toggle, duration preset; page, keys or pad alike - saves immediately and shows
        // the transient Saved pill, so the player knows it stuck without opening devtools.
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
            var key = Keys.D1 + i;
            if (WasKeyPressed(keyboard, _previousKeyboard, key))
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

        // Gamepad: a visible focus the stick/D-Pad moves in either axis and A activates,
        // like a console UI (keyboard-or-gamepad playability; any pad button starts
        // the boot screen, see frb-host.js). Shortcuts work without moving the focus: B
        // stop, X crossfade, Y play/pause, LB/RB previous/next crossfade duration, LT/RT
        // previous/next track. The RIGHT stick owns the master volume from anywhere, so
        // the left stick is free to move the focus and the volume is never a trap.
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

    private static bool WasButtonPressed(GamePadState cur, GamePadState prev, Buttons button) =>
        cur.IsButtonDown(button) && !prev.IsButtonDown(button);

    /// <summary>Tears the sample (and its manager) down with the game.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _sample?.Dispose();
        base.Dispose(disposing);
    }
}
