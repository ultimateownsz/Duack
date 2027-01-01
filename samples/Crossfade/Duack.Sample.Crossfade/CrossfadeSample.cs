using System;
using System.Collections.Generic;
using System.Linq;

namespace Duack.Sample.Crossfade;

/// <summary>
/// The crossfade sample's engine-free behavior: track addressing, the crossfade presets,
/// the transport command surface, and the repeated-track badge — everything the heads
/// share, with no engine type in sight. A head constructs it with its own backend
/// (KNI's MediaPlayer on web, SoundEffect on desktop) and an already-loaded manifest,
/// then translates its input into the calls here. The public surface is what the UI reads.
/// </summary>
public sealed class CrossfadeSample : IDisposable
{
    private readonly MusicPlaylistController _controller;
    private readonly MusicManager _manager;
    private readonly PlaylistConfig _playlists;
    private readonly AudioConfig _config;
    private float _originalCrossfade;
    private bool _crossfadeEnabled = true;
    private readonly float[] _crossfadePresets = new[] { 4f, 8f, 12f, 16f };
    private int _crossfadePresetIndex = 0;

    private readonly string[] _tracks;
    private int _current;
    private float _repeatedBadgeSeconds;

    // The now-playing toast: fed from the manager's current-track readback each frame,
    // so a track change names itself; the heads draw only what the model holds.
    private readonly NowPlayingToast _nowPlaying = new();

    // The gamepad focus model (engine-free, in this sample's own core); this class
    // owns it so every head — and a mock head — drives the identical focus behavior.
    private readonly ControlFocus _focus = new();

    public CrossfadeSample(AudioLibraryManifest manifest, IMusicBackend backend)
    {
        var library = AudioLibrary.FromManifest(manifest);
        _tracks = library.Tracks.ToArray();

        // One single-track playlist per discovered track, via the playlist skill's auto-build:
        // Repeat=Track keeps the current track looping so it does NOT stop abruptly between
        // manual switches; the sample is a manual crossfade showcase, so tracks only advance
        // when a Play() is triggered (which crossfades into the chosen track).
        // Context is the track name and the all-tracks bag is skipped, so the sample's
        // 1/2/3 addressing is unchanged.
        var playlists = library.BuildPlaylists(new AudioLibraryPlaylistOptions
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

        _playlists = playlists;
        _controller = new MusicPlaylistController(playlists);
        ApplyAuthoredFadeOut(_originalCrossfade);
        _manager = new MusicManager(backend, _controller, _config.Music, masterVolume: _config.Buses[BusNames.Master].Volume);

        // Every playlist here is single-track Repeat=Track, so any completion that still has a
        // successor is the track restarting its loop - the moment the badge marks.
        _controller.TrackCompleted += successor =>
        {
            if (successor is not null && _manager.IsPlaying)
                _repeatedBadgeSeconds = 3f;
        };
    }

    /// <summary>Dispose disposes the owned manager (idempotent); afterwards the transport calls throw ObjectDisposedException.</summary>
    public void Dispose() => _manager.Dispose();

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

    /// <summary>The now-playing toast: appears when the active track's identity changes,
    /// holds, fades, re-arms on a mid-fade change. Fed from the manager's current-track
    /// readback (<see cref="MusicManager.CurrentTrack"/>'s name, null when nothing plays);
    /// the heads draw it while <see cref="NowPlayingToast.Visible"/>.</summary>
    public NowPlayingToast NowPlaying => _nowPlaying;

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

    /// <summary>Ticks the engine-free state: the manager mix, the toast's feed off the
    /// manager's current-track readback, and the badge timer.</summary>
    public void Update(float deltaSeconds)
    {
        _manager.Update(deltaSeconds);
        _nowPlaying.Update(_manager.CurrentTrack?.Name, deltaSeconds);
        if (_repeatedBadgeSeconds > 0f)
            _repeatedBadgeSeconds -= deltaSeconds;
    }

    // ---- Focus (input translation stays in the head; the focus model and its actions
    // live here so every head drives the identical behavior) ----

    public void MoveFocus(int delta) => _focus.Move(delta);
    public void RunFocusAction() => RunAction(_focus.Activate(_current, _manager.IsPlaying || _manager.IsPaused));

    // ---- The command surface (keys, pad, and page buttons all land here) ----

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
    /// <summary>Ends the current track: full teardown. The fade-out is passed explicitly
    /// (0 = immediate) because the sample authors long outgoing fades on its tracks, and
    /// Stop's no-argument form would pick those up - the button then faded out over the
    /// whole preset window instead of stopping like the web head does.</summary>
    public void StopPlayback() => _manager.Stop(fadeOutSeconds: 0f);

    public void ToggleCrossfade() => SetCrossfadeEnabled(!_crossfadeEnabled);

    /// <summary>Applies the toggle's state, not just its flip: the settings load calls this
    /// with the persisted value. The body is ToggleCrossfade's, unchanged.</summary>
    private void SetCrossfadeEnabled(bool enabled)
    {
        _crossfadeEnabled = enabled;
        _config.Music.CrossfadeSeconds = enabled ? _originalCrossfade : 0f;
        ApplyAuthoredFadeOut(enabled ? _originalCrossfade : 0f);
    }

    // ---- Player-settings persistence (exp 12, #237): master volume and the duration
    // preset ride the settings store's audio pair; the enabled toggle rides the
    // caller-defined CallerValues table - a gameplay-shaped value the library does not know.

    /// <summary>The CallerValues key the crossfade toggle persists under.</summary>
    public const string CrossfadeEnabledKey = "crossfade_enabled";

    /// <summary>The CallerValues key the selected preset index persists under. The preset is
    /// the sample's own data - its durations (up to 16 s) exceed the audio pair's
    /// CrossfadeSeconds clamp of [0.1, 10], so the index, not the seconds, is the durable
    /// form (exp 12 finding: the audio pair carries the clamped seconds for the library's
    /// own consumers, the caller table carries the sample's exact selection).</summary>
    public const string CrossfadePresetIndexKey = "crossfade_preset_index";

    /// <summary>The CallerValues key the preset's exact seconds persists under. The audio
    /// pair's crossfade_seconds is clamped [0.1, 10] on load, so a 12 s or 16 s preset would
    /// read as a lie in devtools; this key carries the sample's truth (the maintainer's
    /// devtools check caught the clamped 10 for a 12 s selection).</summary>
    public const string CrossfadePresetSecondsKey = "crossfade_preset_seconds";

    /// <summary>
    /// Applies the stored settings. Returns true when a payload was restored, so the head can
    /// tell the player their settings persisted (the visible-persistence UX): volume, the
    /// nearest duration preset, and the crossfade toggle.
    /// </summary>
    public bool LoadPlayerSettings(IPlayerSettingsStore store)
    {
        if (!store.TryLoad(out var settings) || settings is null)
            return false;

        SetMasterVolume(settings.MasterVolume);
        SelectCrossfadePreset(ReadPresetIndex(settings)
            ?? NearestPresetTo(ReadPresetSeconds(settings) ?? settings.CrossfadeSeconds));
        SetCrossfadeEnabled(ReadCrossfadeToggle(settings));
        return true;
    }

    /// <summary>Persists the current state. Master volume and the selected preset are the
    /// audio pair; the toggle is the caller-defined value - the experiment's live proof the
    /// store carries a gameplay setting without the library knowing it.</summary>
    public bool SavePlayerSettings(IPlayerSettingsStore store) => store.Save(new PlayerAudioSettings
    {
        MasterVolume = MasterVolume,
        CrossfadeSeconds = _crossfadePresets[_crossfadePresetIndex],
        CallerValues = new Dictionary<string, System.Text.Json.JsonElement>
        {
            [CrossfadeEnabledKey] = System.Text.Json.JsonSerializer.SerializeToElement(
                _crossfadeEnabled, CallerValuesJsonContext.Default.Boolean),
            [CrossfadePresetIndexKey] = System.Text.Json.JsonSerializer.SerializeToElement(
                _crossfadePresetIndex, CallerValuesJsonContext.Default.Int32),
            [CrossfadePresetSecondsKey] = System.Text.Json.JsonSerializer.SerializeToElement(
                _crossfadePresets[_crossfadePresetIndex], CallerValuesJsonContext.Default.Single),
        },
    });

    private int NearestPresetTo(float seconds)
    {
        var best = _crossfadePresetIndex;
        var bestDistance = float.MaxValue;
        for (var i = 0; i < _crossfadePresets.Length; i++)
        {
            var distance = Math.Abs(_crossfadePresets[i] - seconds);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }
        return best;
    }

    private static bool ReadCrossfadeToggle(PlayerAudioSettings settings) =>
        settings.CallerValues is not null
        && settings.CallerValues.TryGetValue(CrossfadeEnabledKey, out var value)
        && value.ValueKind == System.Text.Json.JsonValueKind.True;

    /// <summary>The stored exact preset seconds, or null when absent (the caller table's
    /// truth, unclamped by the audio pair).</summary>
    private static float? ReadPresetSeconds(PlayerAudioSettings settings) =>
        settings.CallerValues is not null
        && settings.CallerValues.TryGetValue(CrossfadePresetSecondsKey, out var value)
        && value.ValueKind == System.Text.Json.JsonValueKind.Number
        && value.TryGetSingle(out var seconds)
        && float.IsFinite(seconds)
            ? seconds
            : null;

    /// <summary>The stored preset index, or null when absent/out of range (a preset list that
    /// shrank between versions must fall back to nearest-seconds, not crash the load).</summary>
    private int? ReadPresetIndex(PlayerAudioSettings settings)
    {
        if (settings.CallerValues is null
            || !settings.CallerValues.TryGetValue(CrossfadePresetIndexKey, out var value)
            || value.ValueKind != System.Text.Json.JsonValueKind.Number
            || !value.TryGetInt32(out var index))
            return null;

        return (uint)index < (uint)_crossfadePresets.Length ? index : null;
    }

    public void SelectCrossfadePreset(int index)
    {
        if ((uint)index >= (uint)_crossfadePresets.Length)
            return;

        _crossfadePresetIndex = index;
        _originalCrossfade = _crossfadePresets[index];
        if (_crossfadeEnabled)
            _config.Music.CrossfadeSeconds = _originalCrossfade;
        ApplyAuthoredFadeOut(_crossfadeEnabled ? _originalCrossfade : 0f);
    }

    /// <summary>
    /// Authors every track's outgoing fade at the full crossfade window, per the skill's
    /// documented overlap behavior: both volumes follow the equal-power curve for the
    /// whole CrossfadeSeconds, and the outgoing track is stopped when it completes. The
    /// authoring is required because the overlap path defaults an un-authored outgoing
    /// fade to the manager's 0.2s fast fade - the library default a dogfood fix
    /// introduced, which is heard as a cut, not a crossfade. The web head is unaffected:
    /// its sequenced transition derives both phases from CrossfadeSeconds. Zero keeps the
    /// hard cut when the toggle is off.
    /// </summary>
    private void ApplyAuthoredFadeOut(float crossfadeSeconds)
    {
        foreach (var playlist in _playlists.Playlists.Values)
        {
            foreach (var track in playlist.Tracks)
                track.FadeOutSeconds = crossfadeSeconds;
        }
    }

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
}
