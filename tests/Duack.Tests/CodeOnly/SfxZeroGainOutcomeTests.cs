using Duack;

namespace Duack.Tests.CodeOnly;

/// <summary>
/// Pins the zero-effective-gain play outcome (<see cref="SfxPlayResult.MutedZeroGain"/>): a play
/// whose composed gain resolves to zero is reported honestly in the detailed API instead of reading
/// as <see cref="SfxPlayResult.Played"/>, while the whole zero-gain contract stays as it was - the
/// <see cref="SfxManager.ZeroEffectiveGain"/> event fires, the backend is never called, no limiter
/// slot is consumed - and the bool <see cref="SfxManager.Play"/> keeps its documented contract
/// (still true; a zero-gain play is reported, not refused).
/// </summary>
public class SfxZeroGainOutcomeTests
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
        public bool IsPaused => false;
        public TimeSpan Position => TimeSpan.Zero;
        public TimeSpan Duration => TimeSpan.Zero;
        public bool SupportsSeek => false;
        public void Seek(TimeSpan position) { }
        public void Pause() { }
        public void Resume() { }
    }

    private static readonly AudioLibrary Library = AudioLibrary.FromFiles(new[] { "SFX/hit.wav" });

    private static SfxManager CreateManager(FakeBackend backend) => new(
        Library, backend, new MusicManager(
            new FakeMusicBackend(),
            new MusicPlaylistController(new PlaylistConfigBuilder()
                .WithPlaylist("solo", p => p.Track("track", ""))
                .Build()),
            new MusicConfig { CrossfadeSeconds = 0f }));

    [Fact]
    public void A_zero_gain_play_reports_MutedZeroGain_with_the_contract_whole()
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
    public void Play_still_returns_true_for_a_zero_gain_play()
    {
        var sfx = CreateManager(new FakeBackend());
        sfx.MasterVolume = 0f;

        Assert.True(sfx.Play("hit"));
        Assert.Equal(SfxPlayResult.MutedZeroGain, sfx.LastPlayResult);
    }

    [Fact]
    public void PlayAt_still_returns_null_for_a_zero_gain_play()
    {
        var backend = new FakeBackend();
        var sfx = CreateManager(backend);
        sfx.MasterVolume = 0f;

        var voice = sfx.PlayAt("hit", 0f, 0f);

        Assert.Null(voice); // no voice started
        Assert.Equal(SfxPlayResult.MutedZeroGain, sfx.LastPlayResult);
        Assert.Empty(backend.Started);
    }

    [Fact]
    public void A_real_play_still_reports_Played_so_the_member_is_zero_gain_only()
    {
        var sfx = CreateManager(new FakeBackend());

        Assert.Equal(SfxPlayResult.Played, sfx.PlayDetailed("hit"));
        Assert.True(sfx.Play("hit"));
    }
}
