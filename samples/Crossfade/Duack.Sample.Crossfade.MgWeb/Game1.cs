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
    private readonly WebPlayerSettingsStore _settingsStore = new(new LocalStorageKeyValueStorage());
    private (float Master, bool Enabled, int Preset) _persistedState;
    private float _saveFlashSeconds;
    private KeyboardState _previousKeyboard;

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

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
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

        _sample.LoadPlayerSettings(_settingsStore);
        _persistedState = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
    }

    protected override void Update(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();
        _sample.Update(dt);

        var state = (_sample.MasterVolume, _sample.CrossfadeEnabled, _sample.CrossfadePresetIndex);
        if (state != _persistedState)
        {
            _persistedState = state;
            _sample.SavePlayerSettings(_settingsStore);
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

        _previousKeyboard = keyboard;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(15, 17, 21));
        base.Draw(gameTime);
    }

    private static bool WasKeyPressed(KeyboardState cur, KeyboardState prev, Keys key) =>
        cur.IsKeyDown(key) && !prev.IsKeyDown(key);

    /// <summary>Tears the sample (and its manager) down with the game.</summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _sample?.Dispose();
        base.Dispose(disposing);
    }
}
