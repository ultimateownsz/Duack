using System;
using System.Collections.Generic;
using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// EXPERIMENT ONLY (exp/play-detailed-zero-gain, issue #72 open question 3): pins the distinct
/// zero-effective-gain play outcome against the current dishonesty - <c>PlayDetailed</c>
/// reports <see cref="SfxPlayResult.MutedZeroGain"/> instead of <see cref="SfxPlayResult.Played"/>,
/// while the zero-gain contract stays whole (event, no backend call, no limiter slot) and the
/// bool <see cref="SfxManager.Play"/> keeps its documented contract (shape A: still true).
/// These tests ride the experiment branch and are never merged as-is.
/// </summary>
public class PlayDetailedZeroGainExperimentTests
{
    private sealed class FakeBackend : ISfxBackend
    {
        public readonly List<(string Cue, float Pitch, float Volume)> Started = new();

        public bool Play(string cueName, float pitch, float volume)
        {
            Started.Add((cueName, pitch, volume));
            return true;
        }

        public void Stop() { }
    }

    private sealed class FakeMusicBackend : IMusicBackend
    {
        public bool SupportsOverlap => true;
        public bool IsTrackPlaying { get; private set; }
        public event EventHandler? TrackEnded { add { } remove { } }
        public void PlayTrack(string trackName, float initialVolume, float pitch) => IsTrackPlaying = true;
        public void SetActiveVolume(float volume) { }
        public void SetOutgoingVolume(float volume) { }
        public void StopOutgoing() { }
        public void Stop() => IsTrackPlaying = false;
        public void Update(float deltaSeconds) { }
        public bool IsPaused { get; private set; }
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public bool SupportsSeek => false;
        public void Seek(TimeSpan position) { }
        public void Pause() => IsPaused = true;
        public void Resume() => IsPaused = false;
    }

    private static readonly AudioLibrary Library = AudioLibrary.FromFiles(new[] { "SFX/hit.wav" });

    private static SfxManager CreateManager(FakeBackend backend) =>
        new(Library, backend, new MusicManager(
            new FakeMusicBackend(),
            new MusicPlaylistController(new PlaylistConfigBuilder()
                .WithPlaylist("solo", p => p.Track("track", ""))
                .Build(), new Random(1)),
            new MusicConfig { CrossfadeSeconds = 0f }));

    [Fact]
    public void A_zero_gain_play_reports_the_distinct_outcome_with_the_contract_whole()
    {
        var backend = new FakeBackend();
        var sfx = CreateManager(backend);
        sfx.MasterVolume = 0f; // the whole chain composes to zero
        var zeroFired = new List<string>();
        sfx.ZeroEffectiveGain += zeroFired.Add;

        var result = sfx.PlayDetailed("hit");

        Assert.Equal(SfxPlayResult.MutedZeroGain, result);
        Assert.Equal(SfxPlayResult.MutedZeroGain, sfx.LastPlayResult);
        Assert.Equal(new[] { "hit" }, zeroFired); // the event is still the report
        Assert.Empty(backend.Started); // never reaches the backend
        Assert.Equal(0, sfx.ActiveVoiceCount); // and consumes no limiter slot
    }

    [Fact]
    public void Play_keeps_returning_true_for_a_zero_gain_play_under_shape_A()
    {
        var sfx = CreateManager(new FakeBackend());
        sfx.MasterVolume = 0f;

        Assert.True(sfx.Play("hit"));
        Assert.Equal(SfxPlayResult.MutedZeroGain, sfx.LastPlayResult);
    }

    [Fact]
    public void PlayAt_still_returns_null_and_reports_the_distinct_outcome()
    {
        var backend = new FakeBackend();
        var sfx = CreateManager(backend);
        sfx.MasterVolume = 0f;

        var voice = sfx.PlayAt("hit", 0f, 0f);

        Assert.Null(voice); // no voice started, under any shape
        Assert.Equal(SfxPlayResult.MutedZeroGain, sfx.LastPlayResult);
        Assert.Empty(backend.Started);
    }

    [Fact]
    public void A_normal_play_still_reports_Played_so_the_member_is_zero_gain_only()
    {
        var sfx = CreateManager(new FakeBackend());

        Assert.Equal(SfxPlayResult.Played, sfx.PlayDetailed("hit"));
        Assert.Equal(SfxPlayResult.Played, sfx.LastPlayResult);
        Assert.True(sfx.Play("hit"));
    }
}
