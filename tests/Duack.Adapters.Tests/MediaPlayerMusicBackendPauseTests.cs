using System;
using System.Collections.Generic;
using Duack.KNI;
using Xunit;

namespace Duack.Adapters.Tests;

/// <summary>
/// Pins of issue #366 at the adapter seam: the duack-music.js bridge's wantPlaying-aware
/// isStopped() reports a DELIBERATE USER PAUSE as "stopped" (pause() clears wantPlaying, the
/// element is paused). The backend's poll-path natural-end detection must not read that as a
/// track that played to completion — the adapter knows a pause is in effect (_paused), the
/// host does not. Pre-fix, a pause after ~2s of playback fired TrackEnded; the core's
/// Repeat=Track then re-played the track, and the bridge's same-src contract made the paused
/// element resume from its halfway position — the browser's "halfway looping".
/// </summary>
public class MediaPlayerMusicBackendPauseTests
{
    /// <summary>
    /// Fake host speaking the duack-music.js bridge's exact observable contract: one element,
    /// wantPlaying, isStopped() = !element || ended || (!wantPlaying &amp;&amp; paused), play() on the
    /// same src does not reload (the element resumes where it is; an ended element restarts
    /// from zero), pause()/resume() hold the element position.
    /// </summary>
    private sealed class BridgeAudioElementHost : IMediaPlayerHost
    {
        public const float TrackSeconds = 180f;

        private bool _hasElement;
        private bool _wantPlaying;
        private bool _paused = true;
        private bool _ended;
        private string? _src;
        private TimeSpan _position;

        // The real bridge never raises StateChanged (the backend's poll path carries end
        // detection), so neither does this fake.
#pragma warning disable CS0067
        public event EventHandler<EventArgs>? StateChanged;
#pragma warning restore CS0067

        public bool IsPlaying => _hasElement && !_paused && !_ended;
        public bool IsStopped => !_hasElement || _ended || (!_wantPlaying && _paused);
        public float Volume { get; set; } = 1f;
        public bool IsRepeating { get; set; }
        public TimeSpan Duration => TimeSpan.FromSeconds(TrackSeconds);
        public TimeSpan Position => _position;
        public string? CurrentSrc => _src;

        public void Play(string relativeUri)
        {
            _hasElement = true;
            _wantPlaying = true;
            if (_src != relativeUri)
            {
                // A different track: the src swap reloads and the position resets.
                _src = relativeUri;
                _position = TimeSpan.Zero;
                _ended = false;
            }
            else if (_ended)
            {
                // play() on an ended element seeks back to the earliest position.
                _ended = false;
                _position = TimeSpan.Zero;
            }
            _paused = false;
        }

        public void Stop()
        {
            if (!_hasElement) return;
            _paused = true;
            _position = TimeSpan.Zero;
            _ended = false;
            _wantPlaying = false;
        }

        public void Pause()
        {
            if (!_hasElement) return;
            _paused = true;
            _wantPlaying = false;
        }

        public void Resume()
        {
            if (!_hasElement) return;
            _paused = false;
            _wantPlaying = true;
        }

        public bool TrySeek(TimeSpan position)
        {
            if (!_hasElement) return false;
            _position = position;
            return true;
        }

        /// <summary>Advances the element's real-time clock; call once per frame.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!_hasElement || _paused || _ended)
                return;
            _position += TimeSpan.FromSeconds(deltaSeconds);
            if (_position >= Duration)
            {
                _position = Duration;
                _ended = true;
            }
        }
    }

    private static void Tick(BridgeAudioElementHost host, MediaPlayerMusicBackend backend, float seconds, float step = 0.016f)
    {
        var remaining = seconds;
        while (remaining > 0f)
        {
            var dt = MathF.Min(step, remaining);
            host.Tick(dt);
            backend.Update(dt);
            remaining -= dt;
        }
    }

    [Fact]
    public void User_pause_is_not_reported_as_a_natural_track_end()
    {
        var host = new BridgeAudioElementHost();
        var backend = new MediaPlayerMusicBackend(host);
        var ends = new List<object?>();
        backend.TrackEnded += (_, e) => ends.Add(e);

        backend.PlayTrack("c", 1f, 0f);
        Tick(host, backend, 3f);
        Assert.True(backend.Position > TimeSpan.FromSeconds(2));

        // The user pauses: the bridge clears wantPlaying and pauses the element, so the
        // host's IsStopped reads true from here on. That is a PAUSE, not a track end.
        backend.Pause();
        Tick(host, backend, 0.5f);

        Assert.Empty(ends);
    }

    [Fact]
    public void Pause_then_resume_continues_from_the_pause_point()
    {
        var host = new BridgeAudioElementHost();
        var backend = new MediaPlayerMusicBackend(host);

        backend.PlayTrack("c", 1f, 0f);
        Tick(host, backend, 3f);
        var atPause = backend.Position;
        Assert.True(atPause > TimeSpan.FromSeconds(2));

        backend.Pause();
        Tick(host, backend, 0.5f);
        Assert.Equal(atPause, backend.Position);

        backend.Resume();
        Tick(host, backend, 1f);
        Assert.True(backend.Position >= atPause + TimeSpan.FromSeconds(0.9),
            $"the track resumed at {backend.Position} instead of continuing from {atPause}.");
    }

    [Fact]
    public void Real_natural_end_still_reports_exactly_once()
    {
        var host = new BridgeAudioElementHost();
        var backend = new MediaPlayerMusicBackend(host);
        var ends = 0;
        backend.TrackEnded += (_, _) => ends++;

        backend.PlayTrack("c", 1f, 0f);
        // The element plays to its own end with no adapter-side pause involved.
        Tick(host, backend, (float)BridgeAudioElementHost.TrackSeconds + 1f);

        Assert.Equal(1, ends);
    }
}
