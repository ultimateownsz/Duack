using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Duack;
using Duack.Sample.Core;
using Duack.KNI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Platform.Input;

namespace Duack.Sample.Crossfade;

/// <summary>
/// Minimal crossfade showcase: keys 1/2/3 switch between tracks (triggering a crossfade),
/// X toggles crossfade on/off (hard cut vs equal-power ramp), Space plays the next track.
/// A gamepad drives a visible focus: the left stick or D-Pad moves the highlight
/// across the page's controls in either axis and A activates the highlighted one
/// (on the volume slider the stick adjusts the level instead), with shortcuts that
/// work without moving it: B stop, X crossfade, Y play/pause, LB/RB crossfade
/// duration, LT/RT previous/next track. Any pad button starts the boot
/// screen - KNI's web pad registration needs the workaround documented in index.html
/// (#160 evidence). The crossfade toggle is the "Crossfade enabled" checkbox
/// in the transition section; the keyboard's crossfade key is `X`, matching the pad.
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

    private AudioLibrary _library = null!;
    private MusicPlaylistController _controller = null!;
    private MusicManager _manager = null!;
    private AudioConfig _config = null!;
    private float _originalCrossfade;
    private bool _crossfadeEnabled = true;
    private readonly float[] _crossfadePresets = new[] { 4f, 8f, 12f, 16f };
    private int _crossfadePresetIndex = 0;

    private string[] _tracks = Array.Empty<string>();
    private int _current;
    private KeyboardState _previousKeyboard;
    private GamePadState _previousPad;
    private float _previousStickY;
    private float _repeatedBadgeSeconds;

    // Gamepad focus model: which control the pad highlights and what activating
    // it means live in the engine-free ControlFocus (Duack.Sample.Core), pinned
    // headlessly by Duack.Sample.Tests; this class only translates input.
    private readonly ControlFocus _focus = new();
    private float _previousStickX;
    private float _stickAdjustDeadzone = 0.35f;
    private float _stickMoveDeadzone = 0.5f;
    private float _stickAdjustRate = 0.75f;

    public IReadOnlyList<string> Tracks => _tracks;
    public int CurrentTrackIndex => _current;
    public bool CrossfadeEnabled => _crossfadeEnabled;
    public int CrossfadePresetIndex => _crossfadePresetIndex;
    public IReadOnlyList<float> CrossfadePresets => _crossfadePresets;
    public bool IsPlaying => _manager.IsPlaying;
    public bool IsPaused => _manager.IsPaused;
    public TimeSpan Position => _manager.Position;
    public TimeSpan Duration => _manager.Duration;

    /// <summary>The page control the gamepad highlight sits on; the page keys its
    /// pad-focus styling off this (the Control* constants live on ControlFocus).</summary>
    public int SelectedControl => _focus.Selected;

    /// <summary>Master bus volume, live: the page's volume slider and the gamepad's
    /// stick-while-volume-focused both write through here.</summary>
    public float MasterVolume => _manager.MasterVolume;

    public void SetMasterVolume(float volume) => _manager.MasterVolume = Math.Clamp(volume, 0f, 1f);

    /// <summary>Shown briefly after a Repeat=Track restart, so an unattended loop is visible
    /// (Von Restorff: the one moment that differs from the steady state is the one remembered).</summary>
    public bool ShowRepeatedBadge => _repeatedBadgeSeconds > 0f;

    /// <summary>Whether a track is still the live one (playing or paused) — the playlist
    /// highlight and the meter key off this, so a stopped mix reads as stopped everywhere.</summary>
    public bool HasActiveTrack => _manager.IsPlaying || _manager.IsPaused;
    public string CurrentTrackName => _tracks.Length == 0 ? "No tracks found" : _tracks[_current];
    public bool IsTransitioning => _manager.IsTransitioning;
    public float TransitionProgress => _manager.TransitionDurationSeconds <= 0f
        ? 1f
        : Math.Clamp(_manager.TransitionElapsedSeconds / _manager.TransitionDurationSeconds, 0f, 1f);
    public float TransitionElapsedSeconds => _manager.TransitionElapsedSeconds;
    public float TransitionDurationSeconds => _manager.TransitionDurationSeconds;
    public string? TransitionFromTrack => _manager.TransitionFromTrack;
    public string? TransitionToTrack => _manager.TransitionToTrack;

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
        _library = AudioLibrary.FromManifest(manifest);
        _tracks = _library.Tracks.ToArray();

        // One single-track playlist per discovered track, via the playlist skill's auto-build:
        // Repeat=Track keeps the current track looping so it does NOT stop abruptly between
        // manual switches; the sample is a manual crossfade showcase, so tracks only advance
        // when keys 1/2/3 or Space trigger a Play() (which crossfades into the chosen track).
        // Context is the track name and the all-tracks bag is skipped, so the sample's
        // 1/2/3 addressing is unchanged.
        var playlists = _library.BuildPlaylists(new AudioLibraryPlaylistOptions
        {
            AllTracksPlaylistName = null,
            ContextForTrack = name => name,
        });

        _config = new AudioConfigBuilder()
            .WithMasterVolume(1f)
            .WithMusicMasterVolume(1f)
            .WithCrossfadeSeconds(4.0f)
            .Build();
        _crossfadePresetIndex = 0;
        _originalCrossfade = _crossfadePresets[_crossfadePresetIndex];
        _config.Music.CrossfadeSeconds = _originalCrossfade;

        var backend = new MediaPlayerMusicBackend(new KniMediaPlayerHost(), contentRoot: "Content/Audio/Tracks", extension: ".ogg");
        _controller = new MusicPlaylistController(playlists);
        _manager = new MusicManager(backend, _controller, _config.Music, masterVolume: _config.Buses[BusNames.Master].Volume);

        // Every playlist here is single-track Repeat=Track, so any completion that still has a
        // successor is the track restarting its loop - the moment the badge marks.
        _controller.TrackCompleted += successor =>
        {
            if (successor is not null && _manager.IsPlaying)
                _repeatedBadgeSeconds = 3f;
        };
    }

    protected override void LoadContent()
    {
    }

    /// <summary>Simulated seconds accumulated since the game started; the meter's
    /// log divides this by real time to name a slow game clock (the Edge report).</summary>
    public float SimSeconds => _simSeconds;
    private float _simSeconds;

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _simSeconds += dt;
        if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();
        _manager.Update(dt);
        if (_repeatedBadgeSeconds > 0f)
            _repeatedBadgeSeconds -= dt;

        var keyboard = Keyboard.GetState();
        for (int i = 0; i < _tracks.Length && i < 9; i++)
        {
            var key = Keys.D1 + i;
            if (WasKeyPressed(keyboard, _previousKeyboard, key))
            {
                _current = i;
                _manager.Play(_tracks[i]);
            }
        }
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.Space) && _tracks.Length > 0)
        {
            _current = (_current + 1) % _tracks.Length;
            _manager.Play(_tracks[_current]);
        }
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.X))
        {
            _crossfadeEnabled = !_crossfadeEnabled;
            _config.Music.CrossfadeSeconds = _crossfadeEnabled ? _originalCrossfade : 0f;
        }
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.P))
            TogglePlayPause();
        if (WasKeyPressed(keyboard, _previousKeyboard, Keys.S))
            StopPlayback();

        // Gamepad: a visible focus the stick/D-Pad moves in either axis and A activates,
        // like a console UI (C8/C9: keyboard-or-gamepad playability; any pad button starts
        // the boot screen, see frb-host.js). Shortcuts work without moving the focus: B
        // stop, X crossfade, Y play/pause, LB/RB previous/next crossfade duration, LT/RT
        // previous/next track. On the volume slider the stick adjusts the volume instead
        // of moving the focus (the D-Pad still moves, so the slider is never a trap).
        var pad = GamePad.GetState(PlayerIndex.One);
        if (pad.IsConnected)
        {
            var stickY = pad.ThumbSticks.Left.Y;
            var stickX = pad.ThumbSticks.Left.X;
            if (_focus.Selected == ControlFocus.Volume)
            {
                if (Math.Abs(stickY) > _stickAdjustDeadzone)
                    SetMasterVolume(_manager.MasterVolume + Math.Sign(stickY) * _stickAdjustRate * dt);
            }
            else if (StickCrossedDeadzone(stickY, _previousStickY, _stickMoveDeadzone))
            {
                _focus.Move(stickY > 0 ? -1 : 1);
            }
            else if (StickCrossedDeadzone(stickX, _previousStickX, _stickMoveDeadzone))
            {
                _focus.Move(stickX > 0 ? 1 : -1);
            }
            if (WasButtonPressed(pad, _previousPad, Buttons.DPadUp) ||
                WasButtonPressed(pad, _previousPad, Buttons.DPadLeft))
                _focus.Move(-1);
            if (WasButtonPressed(pad, _previousPad, Buttons.DPadDown) ||
                WasButtonPressed(pad, _previousPad, Buttons.DPadRight))
                _focus.Move(1);
            if (WasButtonPressed(pad, _previousPad, Buttons.A))
                RunAction(_focus.Activate(_current, _manager.IsPlaying || _manager.IsPaused));
            if (WasButtonPressed(pad, _previousPad, Buttons.B))
                StopPlayback();
            if (WasButtonPressed(pad, _previousPad, Buttons.X))
                ToggleCrossfade();
            if (WasButtonPressed(pad, _previousPad, Buttons.Y))
                TogglePlayPause();
            if (WasButtonPressed(pad, _previousPad, Buttons.LeftShoulder))
                SelectCrossfadePreset(ControlFocus.Cycle(_crossfadePresetIndex, _crossfadePresets.Length, -1));
            if (WasButtonPressed(pad, _previousPad, Buttons.RightShoulder))
                SelectCrossfadePreset(ControlFocus.Cycle(_crossfadePresetIndex, _crossfadePresets.Length, 1));
            if (pad.Triggers.Left > 0.5f && _previousPad.Triggers.Left <= 0.5f)
                PreviousTrack();
            if (pad.Triggers.Right > 0.5f && _previousPad.Triggers.Right <= 0.5f)
                NextTrack();
            _previousStickY = stickY;
            _previousStickX = stickX;
        }

        _previousKeyboard = keyboard;
        _previousPad = pad;
        base.Update(gameTime);
    }

    /// <summary>True on the frame the stick pushes past deadzone - one move per push,
    /// not one per frame while held.</summary>
    private static bool StickCrossedDeadzone(float current, float previous, float deadzone) =>
        Math.Abs(current) > deadzone && Math.Abs(previous) <= deadzone;

    /// <summary>Runs the action the focus model returns for the highlighted control.</summary>
    private void RunAction(ControlAction action)
    {
        switch (action)
        {
            case ControlAction.PlayTrack:
                SelectTrack(_focus.Selected);
                break;
            case ControlAction.TogglePlayPause:
                TogglePlayPause();
                break;
            case ControlAction.PreviousTrack:
                PreviousTrack();
                break;
            case ControlAction.NextTrack:
                NextTrack();
                break;
            case ControlAction.Stop:
                StopPlayback();
                break;
            case ControlAction.ToggleCrossfade:
                ToggleCrossfade();
                break;
            case ControlAction.SelectPreset:
                SelectCrossfadePreset(_focus.PresetIndex);
                break;
        }
    }

    public void SelectTrack(int index)
    {
        if ((uint)index >= (uint)_tracks.Length)
            return;

        _current = index;
        _manager.Play(_tracks[index]);
    }

    public void NextTrack()
    {
        if (_tracks.Length == 0)
            return;

        _current = (_current + 1) % _tracks.Length;
        _manager.Play(_tracks[_current]);
    }

    public void PreviousTrack()
    {
        if (_tracks.Length == 0)
            return;

        _current = (_current - 1 + _tracks.Length) % _tracks.Length;
        _manager.Play(_tracks[_current]);
    }

    /// <summary>
    /// The one transport button: ▶ Play (stopped) → ⏸ Pause (playing) → ▶ Resume (paused).
    /// Pausing preserves the exact position on both backends and resumes from it (Duack #67) —
    /// the audible check that the position surface survived the pause. The full teardown is the
    /// separate Stop button.
    /// </summary>
    public void TogglePlayPause()
    {
        if (_manager.IsPaused)
            _manager.Resume();
        else if (_manager.IsPlaying)
            _manager.Pause();
        else if (_tracks.Length > 0)
            _manager.Play(_tracks[_current]);
    }

    /// <summary>Ends the current track: full teardown (clears all transition state).</summary>
    public void StopPlayback() => _manager.Stop();

    public void ToggleCrossfade()
    {
        _crossfadeEnabled = !_crossfadeEnabled;
        _config.Music.CrossfadeSeconds = _crossfadeEnabled ? _originalCrossfade : 0f;
    }

    public void SelectCrossfadePreset(int index)
    {
        if ((uint)index >= (uint)_crossfadePresets.Length)
            return;

        _crossfadePresetIndex = index;
        _originalCrossfade = _crossfadePresets[index];
        if (_crossfadeEnabled)
            _config.Music.CrossfadeSeconds = _originalCrossfade;
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(15, 17, 21));
        base.Draw(gameTime);
    }

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);

    private static bool WasButtonPressed(GamePadState cur, GamePadState prev, Buttons button) =>
        cur.IsButtonDown(button) && !prev.IsButtonDown(button);
}
