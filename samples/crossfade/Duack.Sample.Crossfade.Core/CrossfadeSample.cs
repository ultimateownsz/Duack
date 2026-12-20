using System;
using System.Collections.Generic;
using System.Linq;

namespace Duack.Sample.Crossfade.Core;

/// <summary>
/// The crossfade sample's engine-free behavior: track addressing, the crossfade presets,
/// the transport command surface, and the repeated-track badge — everything the heads
/// share, with no engine type in sight. A head constructs it with its own backend
/// (KNI's MediaPlayer on web, SoundEffect on desktop) and an already-loaded manifest,
/// then translates its input into the calls here. The public surface is what the UI reads.
/// </summary>
public sealed class CrossfadeSample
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

    /// <summary>Ticks the engine-free state: the manager mix and the badge timer.</summary>
    public void Update(float deltaSeconds)
    {
        _manager.Update(deltaSeconds);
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

    public void ToggleCrossfade()
    {
        _crossfadeEnabled = !_crossfadeEnabled;
        _config.Music.CrossfadeSeconds = _crossfadeEnabled ? _originalCrossfade : 0f;
        ApplyAuthoredFadeOut(_crossfadeEnabled ? _originalCrossfade : 0f);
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
    /// Authors every track's outgoing fade as a QUARTER of the crossfade window. The
    /// overlap (desktop) backend defaults an un-authored outgoing fade to the manager's
    /// 0.2s fast fade - heard as a cut, not a crossfade - while an outgoing fade spanning
    /// the whole window leaves both tracks audible for its entire length, which the
    /// maintainer's playtest ruled too noisy. A quarter keeps a clear cross region (1s at
    /// the 4s preset, 4s at 16s) that scales with the preset while the incoming track
    /// fades in over the full window. The web head is unaffected: its sequenced transition
    /// derives both phases from CrossfadeSeconds. Zero keeps the hard cut when the toggle
    /// is off.
    /// </summary>
    private void ApplyAuthoredFadeOut(float crossfadeSeconds)
    {
        var fadeOutSeconds = crossfadeSeconds > 0f ? crossfadeSeconds / 4f : 0f;
        foreach (var playlist in _playlists.Playlists.Values)
        {
            foreach (var track in playlist.Tracks)
                track.FadeOutSeconds = fadeOutSeconds;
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
