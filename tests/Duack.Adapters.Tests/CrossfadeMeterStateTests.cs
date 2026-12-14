using System;
using System.Collections.Generic;
using Duack;
using Duack.KNI;
using Xunit;

namespace Duack.Adapters.Tests;

/// <summary>
/// Pin of the crossfade sample's transition-meter state sequence (the widths the
/// page's meter renders): <c>out = transitioning ? 1 - progress : 0</c>,
/// <c>in = transitioning ? progress : (playing or paused ? 1 : 0)</c>. A real
/// <see cref="MusicManager"/> over the real KNI <see cref="MediaPlayerMusicBackend"/>
/// and a fake platform host that models Chromium's element-load gap (the player
/// reports not-playing while the swapped src loads) must produce a meter that moves
/// in one direction only: once a transition starts it stays transitioning until it
/// ends, progress never runs backward, and the steady-state widths never flap.
/// The sample's meter flicker report (Edge-only) must not come from this state.
/// </summary>
public class CrossfadeMeterStateTests
{
    private const float Fade = 1f;
    private const float Step = 1f / 60f;

    private static PlaylistConfig TwoTracks() => new()
    {
        Playlists =
        {
            ["track-a"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = "track-a", Context = "Overworld" } },
                Repeat = PlaylistRepeatMode.Track,
            },
            ["track-b"] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = "track-b", Context = "Overworld" } },
                Repeat = PlaylistRepeatMode.Track,
            },
        },
    };

    private sealed record Sample(bool Transitioning, float Progress, float Out, float In, bool Playing);

    private static List<Sample> Run(bool hostPlaysThroughLoad)
    {
        var host = new FakeMediaPlayerHost();
        var backend = new MediaPlayerMusicBackend(host, settleSeconds: 0.25f);
        var manager = new MusicManager(
            backend, new MusicPlaylistController(TwoTracks()),
            new MusicConfig { CrossfadeSeconds = Fade });

        manager.Play("track-a", fadeInSeconds: 0f);
        for (var t = 0f; t < 1f; t += Step)
            manager.Update(Step);

        var samples = new List<Sample>();
        var loadGapSeconds = 0f;
        manager.Play("track-b");
        for (var t = 0f; t < Fade * 3 + 1f; t += Step)
        {
            manager.Update(Step);

            // Model the element's src load after the swap: on Chromium the <audio>
            // element is not playing while it fetches/decodes the new src; Firefox
            // reports playing straight through. The host's readback flaps for 0.5s.
            if (!hostPlaysThroughLoad)
            {
                host.ForceNotPlaying = true;
                loadGapSeconds += Step;
                if (loadGapSeconds >= 0.5f)
                    host.ForceNotPlaying = false;
            }

            var p = manager.IsTransitioning && manager.TransitionDurationSeconds > 0f
                ? Math.Clamp(manager.TransitionElapsedSeconds / manager.TransitionDurationSeconds, 0f, 1f)
                : 0f;
            var outWidth = manager.IsTransitioning ? (1f - p) * 100f : 0f;
            var inWidth = manager.IsTransitioning ? p * 100f : (manager.IsPlaying || manager.IsPaused ? 100f : 0f);
            samples.Add(new Sample(manager.IsTransitioning, p, outWidth, inWidth, manager.IsPlaying));
        }
        return samples;
    }

    [Fact]
    public void OnceStarted_TheTransition_HoldsUntilItEnds()
    {
        var samples = Run(hostPlaysThroughLoad: true);
        var reentered = false;
        var seenTrue = false;
        foreach (var s in samples)
        {
            if (s.Transitioning) seenTrue = true;
            else if (seenTrue && s.Transitioning) reentered = true;
        }
        Assert.False(reentered, "IsTransitioning flipped false and back mid-transition");
        Assert.True(seenTrue, "the crossfade never started");
    }

    [Fact]
    public void MeterProgress_NeverRunsBackward_MidTransition()
    {
        var samples = Run(hostPlaysThroughLoad: true);
        float previous = -1f;
        foreach (var s in samples)
        {
            if (!s.Transitioning) { previous = -1f; continue; }
            if (previous >= 0f)
                Assert.True(s.Progress >= previous - 0.0001f,
                    $"progress ran backward: {previous:0.###} -> {s.Progress:0.###}");
            previous = s.Progress;
        }
    }

    [Fact]
    public void MeterWidths_MoveMonotonically_ThroughTheFade()
    {
        var samples = Run(hostPlaysThroughLoad: true);
        float? outPrev = null, inPrev = null;
        foreach (var s in samples)
        {
            if (!s.Transitioning) { outPrev = inPrev = null; continue; }
            if (outPrev is { } o)
                Assert.True(s.Out <= o + 0.01f, $"out width jumped up: {o:0.##} -> {s.Out:0.##}");
            if (inPrev is { } i)
                Assert.True(s.In >= i - 0.01f, $"in width jumped down: {i:0.##} -> {s.In:0.##}");
            outPrev = s.Out; inPrev = s.In;
        }
    }

    [Fact]
    public void HostFlappingDuringLoad_DoesNotMoveTheMeter()
    {
        var samples = Run(hostPlaysThroughLoad: false);
        float? outPrev = null, inPrev = null;
        foreach (var s in samples)
        {
            if (!s.Transitioning) { outPrev = inPrev = null; continue; }
            if (outPrev is { } o)
                Assert.True(s.Out <= o + 0.01f, $"out width jumped up during the load gap: {o:0.##} -> {s.Out:0.##}");
            if (inPrev is { } i)
                Assert.True(s.In >= i - 0.01f, $"in width dropped during the load gap: {i:0.##} -> {s.In:0.##}");
            outPrev = s.Out; inPrev = s.In;
        }
    }

    [Fact]
    public void AfterTheTransition_TheSteadyState_DoesNotFlap()
    {
        var samples = Run(hostPlaysThroughLoad: false);
        Sample? endedAt = null;
        foreach (var s in samples)
            if (s.Transitioning) endedAt = s;
        var after = samples[(samples.IndexOf(endedAt!) + 1)..];
        Assert.All(after, s => Assert.Equal(0f, s.Out));
        Assert.All(after, s => Assert.Equal(100f, s.In));
    }
}
