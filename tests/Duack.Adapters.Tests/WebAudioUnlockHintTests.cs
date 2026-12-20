using System.IO;
using System.Reflection;
using Xunit;

namespace Duack.Adapters.Tests;

/// <summary>
/// Regression tests for the shared web host's audio-unlock flow
/// (<c>src/Duack.KNI/wwwroot/webaudio-sfx.js</c>): the amber on-screen hint plus the
/// first-gesture <c>AudioContext.resume()</c> that Chromium's autoplay policy requires
/// when a page was started without a click or keypress (e.g. from a gamepad, which is
/// not a user-activation gesture). The repo has no JS test stack, so these tests pin
/// the shipped script's contract markers and the sample copy's sync with it: a drift
/// that drops the gesture wiring, the hint, or the sample's copy of either fails here
/// (#162 evidence run proved the flow; this file guards it landing and staying).
/// </summary>
public static class WebAudioUnlockHintTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Duack.slnx")))
            dir = dir.Parent;
        Assert.True(dir is not null, "Repo root with Duack.slnx not found above the test assembly.");
        return dir!.FullName;
    }

    private static string SharedWebAudioJs() =>
        File.ReadAllText(Path.Combine(RepoRoot(), "src", "Duack.KNI", "wwwroot", "webaudio-sfx.js"));

    [Fact]
    public static void UnlockFlow_ListensForRealGestures()
    {
        var js = SharedWebAudioJs();
        Assert.Contains("document.addEventListener('pointerdown'", js);
        Assert.Contains("document.addEventListener('keydown'", js);
    }

    [Fact]
    public static void UnlockFlow_ResumesOnlyWhileSuspended()
    {
        var js = SharedWebAudioJs();
        Assert.Contains("audioContext.state === 'suspended'", js);
        Assert.Contains("audioContext.resume()", js);
    }

    [Fact]
    public static void UnlockFlow_ShowsHintUntilRunning()
    {
        var js = SharedWebAudioJs();
        Assert.Contains("'audio-hint'", js);
        Assert.Contains("state === 'running'", js);
        Assert.Contains("audioHint.style.display = 'none'", js);
        Assert.Contains("audioHint.style.display = 'block'", js);
    }

    [Fact]
    public static void UnlockFlow_ShowsHintFromPageLoadNotFromAudioRequest()
    {
        var js = SharedWebAudioJs();
        // The hint must not be gated on the backend constructing (which happens at the
        // start click - the very gesture that unlocks audio, so a gated hint surfaced
        // for a split second and vanished, instead of showing from page load).
        Assert.DoesNotContain("audioRequested", js);
        Assert.Contains("const running = audioContext && audioContext.state === 'running';", js);
    }

    [Fact]
    public static void UnlockFlow_ExportsResumeAndStateForDiagnostics()
    {
        var js = SharedWebAudioJs();
        Assert.Contains("resumeAudioContext,", js);
        Assert.Contains("        state,", js);
    }

    [Fact]
    public static void SampleWebHosts_ServeTheSharedScriptUnmodified()
    {
        var shared = File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Duack.KNI", "wwwroot", "webaudio-sfx.js"));
        // The GitHub Pages deployment publishes the Crossfade sample, so it must
        // serve the shared script too - an out-of-date copy there ships no unlock
        // hint to the deployed site at all.
        var samples = new[]
        {
            Path.Combine(RepoRoot(), "samples", "story", "Duack.Sample.Story.Web", "wwwroot", "webaudio-sfx.js"),
            Path.Combine(RepoRoot(), "samples", "crossfade", "Duack.Sample.Crossfade.Web", "wwwroot", "webaudio-sfx.js"),
        };
        foreach (var sample in samples)
        {
            var copy = File.ReadAllBytes(sample);
            Assert.True(shared.Length == copy.Length, $"{sample} length drifted from the shared web host copy.");
            for (var i = 0; i < shared.Length; i++)
                Assert.True(shared[i] == copy[i], $"{sample} differs from the shared web host copy at byte {i}.");
        }
    }
}
