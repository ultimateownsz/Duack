using System.Collections.Generic;
using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins the transition meter's clock on the sequenced (web) path: what the crossfade
/// sample's meter renders is <see cref="MusicManager.TransitionElapsedSeconds"/> divided
/// by <see cref="MusicManager.TransitionDurationSeconds"/>, so a smooth meter means the
/// clock is monotonic, advances by at most one frame's delta per tick (no jump can move
/// the bar more than the frame it belongs to), and is continuous across the
/// fade-out to fade-in phase boundary. The browser-reported stutter (#112) was
/// presentation-side; these tests pin the half that is observable headless.
/// </summary>
public class TransitionClockTests
{
    /// <summary>Single-instance fake (the web head's shape: no overlap).</summary>
    private sealed class FakeMusicBackend : IMusicBackend
    {
        public bool SupportsOverlap => false;
        public List<(string Name, float InitialVolume)> Played { get; } = new();
        public List<float> ActiveVolumes { get; } = new();
        public bool IsTrackPlaying { get; private set; }
        public event EventHandler? TrackEnded;

        public void PlayTrack(string trackName, float initialVolume = 1f, float pitch = 0f)
        {
            Played.Add((trackName, initialVolume));
            IsTrackPlaying = true;
        }

        public void SetActiveVolume(float volume) => ActiveVolumes.Add(volume);
        public void SetOutgoingVolume(float volume) { }
        public void StopOutgoing() { }
        public void Stop() => IsTrackPlaying = false;
        public void Pause() { }
        public void Resume() { }
        public bool IsPaused => false;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public void Seek(TimeSpan position) { }
        public bool SupportsSeek => false;
        public void Update(float deltaSeconds) { }

        /// <summary>Simulates the active track reaching its end (completion detection).</summary>
        public void RaiseTrackEnded()
        {
            IsTrackPlaying = false;
            TrackEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    private static PlaylistConfig TwoTrackPlaylist() => new()
    {
        Playlists =
        {
            ["main"] = new PlaylistDefinition
            {
                Tracks =
                {
                    new PlaylistTrack { Name = "overworld", Context = "Overworld" },
                    new PlaylistTrack { Name = "battle", Context = "Battle" },
                },
                Repeat = PlaylistRepeatMode.Off,
            },
        },
    };

    private static (MusicManager Manager, FakeMusicBackend Backend) SequencedManager(float crossfadeSeconds)
    {
        var backend = new FakeMusicBackend();
        var manager = new MusicManager(backend, new MusicPlaylistController(TwoTrackPlaylist()),
            new MusicConfig { CrossfadeSeconds = crossfadeSeconds });
        return (manager, backend);
    }

    /// <summary>Steps the manager in fixed frames and collects the meter's clock each tick.</summary>
    private static List<float> Tick(MusicManager manager, float deltaSeconds, int frames)
    {
        var samples = new List<float>(frames);
        for (var i = 0; i < frames; i++)
        {
            manager.Update(deltaSeconds);
            samples.Add(manager.IsTransitioning ? manager.TransitionElapsedSeconds : -1f);
        }
        return samples;
    }

    [Fact]
    public void Fresh_fade_in_clock_is_monotonic_and_frame_bounded()
    {
        const float dt = 1f / 60f;
        const float crossfade = 1f;
        var (manager, _) = SequencedManager(crossfade);

        manager.Play("main");

        var samples = Tick(manager, dt, frames: (int)(crossfade / dt) + 4);
        var live = samples.Where(s => s >= 0f).ToList();

        Assert.True(live.Count >= 2, "a fresh fade-in must report a transition for at least two frames");
        AssertMonotonic(live);
        AssertFrameBounded(live, dt);
        // The meter must finish: the last live sample is within a frame of the full duration
        // (the frame that completes the transition flips IsTransitioning, so it is never live).
        Assert.InRange(live[^1], crossfade - 2f * dt, crossfade);
        // And once the transition ends it stays ended (no resurrection blip on the meter):
        // after the first -1, every later sample is -1 too.
        var firstEnded = samples.IndexOf(-1f);
        Assert.True(firstEnded >= 0, "the transition must end within the frame budget");
        Assert.DoesNotContain(samples.Skip(firstEnded + 1), s => s >= 0f);
    }

    [Fact]
    public void Sequenced_crossfade_clock_is_continuous_across_the_phase_boundary()
    {
        const float dt = 1f / 60f;
        const float crossfade = 1f;
        var (manager, _) = SequencedManager(crossfade);

        manager.Play("main");

        // The fresh fade-in is itself a transition; tick until it reaches steady state
        // (the crossfade below must start from steady, not mid-fade-in).
        var steady = false;
        for (var i = 0; i < 300 && !steady; i++)
        {
            manager.Update(dt);
            steady = !manager.IsTransitioning;
        }
        Assert.True(steady, "the fresh fade-in must reach steady state before the crossfade");

        // Crossfade to the other track: fade-out (half) then fade-in (half) = the full duration.
        manager.Play("main", startIndex: 1);
        var samples = Tick(manager, dt, frames: (int)(crossfade / dt) + 4);
        var live = samples.Where(s => s >= 0f).ToList();

        Assert.True(live.Count >= 2, "a sequenced crossfade must report a transition for at least two frames");
        AssertMonotonic(live);
        // The stutter property: no frame advances the clock by more than one frame's delta —
        // across the fade-out to fade-in boundary the value must not jump ahead.
        AssertFrameBounded(live, dt);
        Assert.InRange(live[^1], crossfade - 2f * dt, crossfade);
    }

    [Fact]
    public void Meter_ratio_is_monotonic_and_bounded()
    {
        // The sample renders clamp(elapsed / duration): pin the ratio the meter actually shows.
        const float dt = 1f / 60f;
        const float crossfade = 1f;
        var (manager, _) = SequencedManager(crossfade);

        manager.Play("main");
        manager.Play("main", startIndex: 1);

        var previous = 0f;
        for (var i = 0; i < (int)(crossfade / dt) + 4; i++)
        {
            manager.Update(dt);
            if (!manager.IsTransitioning)
                continue;

            var ratio = manager.TransitionDurationSeconds <= 0f
                ? 1f
                : Math.Clamp(manager.TransitionElapsedSeconds / manager.TransitionDurationSeconds, 0f, 1f);
            Assert.InRange(ratio, 0f, 1f);
            Assert.True(ratio >= previous - 1e-6f, $"the meter ratio went backwards: {previous} -> {ratio} at frame {i}");
            previous = ratio;
        }

        // The last live frame sits one frame short of full (the completing frame flips
        // IsTransitioning), so reaching within one frame is the end as far as the meter shows.
        Assert.True(previous > 1f - 2f * dt / crossfade, $"the meter ratio must reach the end, reached {previous}");
    }

    private static void AssertMonotonic(List<float> samples)
    {
        for (var i = 1; i < samples.Count; i++)
            Assert.True(samples[i] >= samples[i - 1] - 1e-6f,
                $"the transition clock went backwards: {samples[i - 1]} -> {samples[i]} at sample {i}");
    }

    private static void AssertFrameBounded(List<float> samples, float dt)
    {
        for (var i = 1; i < samples.Count; i++)
            Assert.True(samples[i] - samples[i - 1] <= dt + 1e-6f,
                $"the transition clock jumped more than one frame at sample {i}: {samples[i - 1]} -> {samples[i]} (dt {dt})");
    }
}
