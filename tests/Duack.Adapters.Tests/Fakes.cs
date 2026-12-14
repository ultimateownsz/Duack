using System;
using Duack.KNI;

namespace Duack.Adapters.Tests;

/// <summary>
/// Fake <see cref="IMediaPlayerHost"/> modelling a single-track platform player. Tests drive state
/// transitions explicitly so the backend's stale-signal guard can be exercised deterministically.
/// </summary>
internal sealed class FakeMediaPlayerHost : IMediaPlayerHost
{
    public event EventHandler<EventArgs>? StateChanged;

    public bool IsStopped => !IsPlaying;
    private bool _isPlaying;
    public bool IsPlaying => !_forceNotPlaying && _isPlaying;

    /// <summary>Models a platform element that reports not-playing while a swapped src
    /// loads (Chromium's audio element during a crossfade's swap); tests flip it to
    /// reproduce the load gap without driving the backend's own state machine.</summary>
    public bool ForceNotPlaying { get; set; }
    public float Volume { get; set; }
    public bool IsRepeating { get; set; }

    public string? LastUri { get; private set; }
    public int PlayCount { get; private set; }
    public int StopCount { get; private set; }
    public Exception? ThrowOnPlay { get; set; }

    public TimeSpan Position { get; set; }
    public TimeSpan Duration { get; set; }
    public int SeekCount { get; private set; }
    public TimeSpan? LastSeek { get; private set; }
    public bool SeekResult { get; set; } = true;

    /// <summary>Models the element refusing fastSeek while it is still loading the src the
    /// swap just set: the first N TrySeek calls return false and apply nothing.</summary>
    public int FailFirstSeekCount { get; set; }

    /// <summary>Models the element's async src load: the next TrySeek "succeeds" but the load
    /// resets currentTime to zero (the browser's documented behavior for a seek before
    /// loadedmetadata); the seek is eaten, and only a re-apply after the load can stick.</summary>
    public bool ResetPositionOnNextSeek { get; set; }
    public int LoadResetCount { get; private set; }

    /// <summary>Models an element that accepts the seek but never moves its audible position
    /// (a muted/not-yet-loaded player): every TrySeek reports success while Position stays put.</summary>
    public bool IgnoreSeekPosition { get; set; }

    public bool TrySeek(TimeSpan position)
    {
        SeekCount++;
        LastSeek = position;
        if (SeekCount <= FailFirstSeekCount)
            return false;
        if (ResetPositionOnNextSeek)
        {
            ResetPositionOnNextSeek = false;
            LoadResetCount++;
            Position = TimeSpan.Zero;
            return SeekResult;
        }
        if (SeekResult && !IgnoreSeekPosition)
            Position = position;
        return SeekResult;
    }

    public void Play(string relativeUri)
    {
        if (ThrowOnPlay != null)
            throw ThrowOnPlay;
        LastUri = relativeUri;
        PlayCount++;
        _isPlaying = true;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        StopCount++;
        _isPlaying = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Pause() { }

    public void Resume() { }

    /// <summary>Simulates the platform finishing the current track (state -> stopped + event).</summary>
    public void SimulateNaturalEnd()
    {
        _isPlaying = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops playback WITHOUT raising <see cref="StateChanged"/>, modelling a missed event.</summary>
    public void StopWithoutEvent()
    {
        StopCount++;
        _isPlaying = false;
    }

    /// <summary>Raises a state change WITHOUT altering playback, to model a late/stale event.</summary>
    public void RaiseStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}