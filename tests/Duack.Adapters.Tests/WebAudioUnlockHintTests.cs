using System.IO;
using System.Reflection;
using Xunit;

namespace Duack.Adapters.Tests;

/// <summary>
/// Regression tests for the shared web host's audio-unlock flow
/// (<c>src/Duack.KNI/wwwroot/duack-webaudio.js</c>): the amber on-screen hint plus the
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
        File.ReadAllText(Path.Combine(RepoRoot(), "src", "Duack.KNI", "wwwroot", "duack-webaudio.js"));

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
        var shared = File.ReadAllBytes(Path.Combine(RepoRoot(), "src", "Duack.KNI", "wwwroot", "duack-webaudio.js"));
        // The KNI-based web heads (the GitHub Pages deployment publishes the crossfade
        // one) must serve the shared bridge too - an out-of-date copy there ships no
        // unlock hint to the deployed site at all. Both adapters author their own copy of
        // the same bridge (the per-adapter-package ruling); the heads' copies must match
        // their adapter's byte for byte. The legacy window.DuackWebAudio global is gone:
        // every head now serves the window.DuackAudio.sfx contract.
        var samples = new[]
        {
            Path.Combine(RepoRoot(), "samples", "Story", "Duack.Sample.Story.Web", "wwwroot", "duack-webaudio.js"),
            Path.Combine(RepoRoot(), "samples", "Crossfade", "Duack.Sample.Crossfade.KNI", "wwwroot", "duack-webaudio.js"),
        };
        foreach (var sample in samples)
        {
            var copy = File.ReadAllBytes(sample);
            Assert.True(shared.Length == copy.Length, $"{sample} length drifted from the shared web host copy.");
            for (var i = 0; i < shared.Length; i++)
                Assert.True(shared[i] == copy[i], $"{sample} differs from the shared web host copy at byte {i}.");
        }
    }

    [Fact]
    public static void MonoGameWebHost_ServesTheDuackAudioBridges()
    {
        // The MonoGame.Web head's music/sfx bridges live in the Duack.MonoGame.Web adapter
        // and are build-copied into the head's wwwroot (gitignored, like the manifest-driven
        // audio). The repo-tracked sources are the adapter's; the head's page must load the
        // music bridge beside index.html and before the boot module, and the exported
        // command surface must carry the head's assembly name after the rename.
        var adapterMusic = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Duack.MonoGame.Web", "wwwroot", "duack-music.js"));
        Assert.Contains("window.DuackAudio.music", adapterMusic);
        Assert.Contains("retryIfBlocked", adapterMusic);
        Assert.Contains("wantPlaying", adapterMusic);

        var adapterSfx = File.ReadAllText(Path.Combine(RepoRoot(), "src", "Duack.MonoGame.Web", "wwwroot", "duack-webaudio.js"));
        Assert.Contains("window.DuackAudio.sfx", adapterSfx);
        Assert.DoesNotContain("window.DuackWebAudio", adapterSfx);

        var index = File.ReadAllText(Path.Combine(RepoRoot(), "samples", "Crossfade", "Duack.Sample.Crossfade.Web", "wwwroot", "index.html"));
        Assert.Contains("<script src=\"duack-music.js\"></script>", index);
        Assert.Contains("<script src=\"duack-webaudio.js\"></script>", index);
        Assert.Contains("Duack.Sample.Crossfade.Web.dll", index);
    }

    [Fact]
    public static void KniCrossfadeHead_RidesTheSharedDuackAudioBridges()
    {
        // The .KNI head's music moved onto the same duack-music.js bridge the MonoGame.Web
        // head uses (the JS audio layer is one layer across web heads; the maintainer's
        // #297 ruling), so its page must load both bridges and its Game1 must construct the
        // element host — a KniMediaPlayerHost here would look for a music bridge the page
        // no longer needs and the nkast stack the head left behind.
        var game1 = File.ReadAllText(Path.Combine(RepoRoot(), "samples", "Crossfade", "Duack.Sample.Crossfade.KNI", "Game1.cs"));
        Assert.Contains("new AudioElementMediaPlayerHost()", game1);
        Assert.DoesNotContain("new KniMediaPlayerHost()", game1);

        var index = File.ReadAllText(Path.Combine(RepoRoot(), "samples", "Crossfade", "Duack.Sample.Crossfade.KNI", "wwwroot", "index.html"));
        Assert.Contains("<script src=\"duack-music.js\"></script>", index);
        Assert.Contains("<script src=\"duack-webaudio.js\"></script>", index);
        Assert.DoesNotContain("webaudio-sfx.js", index);
    }
}
