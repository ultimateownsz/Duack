using System;
using Duack;
using Duack.Sample.Crossfade;

namespace Duack.Sample.Crossfade.MockHead;

/// <summary>
/// A silent IMusicBackend for the mock head: it stands where an Android/iOS backend
/// would, proving the core constructs and drives against any backend without an
/// engine package on the reference graph (exp 15, #240).
/// </summary>
public sealed class SilentMusicBackend : IMusicBackend
{
    public bool SupportsOverlap => false;
    public bool SupportsSeek => false;
    public bool IsPaused => false;
    public bool IsTrackPlaying => false;
    public TimeSpan Position => TimeSpan.Zero;
    public TimeSpan Duration => TimeSpan.Zero;
    public event EventHandler? TrackEnded { add { } remove { } }
    public void PlayTrack(string trackName, float initialVolume, float pitch) { }
    public void SetActiveVolume(float volume) { }
    public void SetOutgoingVolume(float volume) { }
    public void StopOutgoing() { }
    public void Stop() { }
    public void Pause() { }
    public void Resume() { }
    public void Seek(TimeSpan position) { }
    public void Update(float deltaSeconds) { }
}
