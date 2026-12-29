using System;
using System.Collections.Generic;
using Duack;
using Duack.Sample.Crossfade;

namespace Duack.Sample.Crossfade.Tests;

/// <summary>
/// Pins the sample's crossfade wiring against a backend that overlaps (the desktop head's
/// SoundEffectMusicBackend): the authored outgoing fade must make a track switch a real
/// equal-power crossfade over the selected duration - not the manager's 0.2s fast-fade
/// default, which the ear hears as a hard cut ("no crossfade at all").
/// </summary>
public class CrossfadeSampleTests
{
    private static AudioLibraryManifest Manifest(params string[] tracks) => new()
    {
        Tracks = new List<string>(tracks),
    };

    private static void Advance(CrossfadeSample sample, FakeOverlapBackend backend, float seconds, float step = 0.016f)
    {
        for (var t = 0f; t < seconds; t += step)
            sample.Update(step);
    }

    [Fact]
    public void Overlap_switch_fades_the_outgoing_track_over_the_whole_window()
    {
        // The skill's documented overlap behavior: both volumes follow the equal-power
        // curve for the whole CrossfadeSeconds. A quarter of the way into the 4s fade the
        // outgoing gain is still near full - the 0.2s library default would already be
        // silent, which reads as a cut.
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.SelectTrack(0);
        Advance(sample, backend, 4.5f);   // let the first fade-in settle

        sample.SelectTrack(1);             // overlap switch at the 4s preset
        Advance(sample, backend, 1.0f);   // a quarter into the window

        Assert.True(sample.IsTransitioning);
        Assert.True(
            backend.OutgoingVolumes.Count > 0 && backend.OutgoingVolumes[^1] > 0.9f,
            $"the outgoing track must still be near full volume a quarter into the fade, " +
            $"was {backend.OutgoingVolumes[^1]}");
    }

    [Fact]
    public void Overlap_switch_completes_and_stops_the_outgoing_track()
    {
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.SelectTrack(0);
        Advance(sample, backend, 4.5f);

        sample.SelectTrack(1);
        Advance(sample, backend, 4.5f);   // past the full 4s crossfade

        Assert.False(sample.IsTransitioning);
        Assert.True(backend.OutgoingStops >= 1, "the outgoing track must be stopped once the crossfade completes");
    }

    [Fact]
    public void Disabled_crossfade_cuts_instead_of_fading()
    {
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.SelectTrack(0);
        Advance(sample, backend, 4.5f);

        sample.ToggleCrossfade();         // off: a switch must be a hard cut
        sample.SelectTrack(1);
        sample.Update(0.016f);

        Assert.False(sample.IsTransitioning);
        Assert.True(
            backend.OutgoingVolumes.Count > 0 && backend.OutgoingVolumes[^1] <= 0.001f,
            $"the outgoing track must be silent on the first frame of a hard cut, " +
            $"was {backend.OutgoingVolumes[^1]}");
    }

    [Fact]
    public void Selecting_a_longer_preset_lengthens_the_outgoing_fade()
    {
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.SelectCrossfadePreset(3);  // 16s window
        sample.SelectTrack(0);
        Advance(sample, backend, 16.5f);

        sample.SelectTrack(1);
        Advance(sample, backend, 4.0f);   // a quarter into the 16s window

        Assert.True(sample.IsTransitioning);
        Assert.True(
            backend.OutgoingVolumes.Count > 0 && backend.OutgoingVolumes[^1] > 0.9f,
            $"the outgoing fade must span the whole preset (near full a quarter in at 16s), " +
            $"was {backend.OutgoingVolumes[^1]}");
    }

    [Fact]
    public void Stop_tears_down_immediately_despite_the_authored_fades()
    {
        // Stop's no-argument form picks up the active track's authored fade-out, and this
        // sample authors long ones - the button would then fade out over the whole preset
        // window instead of stopping like the web head. StopPlayback passes an explicit
        // zero so the backend is torn down on the same frame.
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.SelectTrack(0);
        Advance(sample, backend, 4.5f);

        sample.StopPlayback();
        sample.Update(0.016f);

        Assert.False(sample.IsPlaying);
        Assert.True(backend.StopCalls >= 1, "Stop must tear the backend down immediately, not fade");
    }

    [Fact]
    public void Dispose_is_idempotent()
    {
        // The sample owns its manager privately; Dispose forwards to the manager's
        // idempotent Dispose, so the heads may tear down more than once without harm.
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.Dispose();
        sample.Dispose();
    }

    [Fact]
    public void Transport_calls_after_dispose_throw()
    {
        // The transport calls flow through to the disposed manager, which throws
        // ObjectDisposedException for every playback-driving method (skill 8a).
        var backend = new FakeOverlapBackend();
        var sample = new CrossfadeSample(Manifest("battle", "hospital"), backend);

        sample.Dispose();

        Assert.Throws<ObjectDisposedException>(() => sample.Update(0.016f));
        Assert.Throws<ObjectDisposedException>(() => sample.SelectTrack(0));
        Assert.Throws<ObjectDisposedException>(() => sample.TogglePlayPause());
        Assert.Throws<ObjectDisposedException>(() => sample.StopPlayback());
    }

    /// <summary>An overlap backend that records the volume stream the manager commands.</summary>
    private sealed class FakeOverlapBackend : IMusicBackend
    {
        public List<float> ActiveVolumes { get; } = new();
        public List<float> OutgoingVolumes { get; } = new();
        public int OutgoingStops { get; private set; }
        public int StopCalls { get; private set; }

        public bool SupportsOverlap => true;
        public bool IsTrackPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public bool SupportsSeek => false;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public event EventHandler? TrackEnded;

        public void PlayTrack(string trackName, float initialVolume, float pitch)
        {
            IsTrackPlaying = true;
            ActiveVolumes.Add(initialVolume);
        }

        public void SetActiveVolume(float volume) => ActiveVolumes.Add(volume);
        public void SetOutgoingVolume(float volume) => OutgoingVolumes.Add(volume);
        public void StopOutgoing() => OutgoingStops++;
        public void Stop() { StopCalls++; IsTrackPlaying = false; }
        public void Pause() => IsPaused = true;
        public void Resume() => IsPaused = false;
        public void Seek(TimeSpan position) { }
        public void Update(float deltaSeconds) { }

        public void RaiseTrackEnded()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }
}
