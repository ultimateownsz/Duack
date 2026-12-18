namespace DuackCli.Tests;

/// <summary>
/// The end-to-end duration read: a real OGG produced by the CLI's own encoder still answers a
/// duration through the (now core-ward) <see cref="Duack.AudioDuration"/> reader (#207 moved it
/// core-ward; the encoder half stays here, so the pair's end-to-end test lives in this suite).
/// </summary>
public class AudioDurationEndToEndTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-duration-e2e-" + Guid.NewGuid().ToString("N"));

    public AudioDurationEndToEndTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    [Fact]
    public void A_real_encode_still_reads_a_duration()
    {
        var wav = Path.Combine(_dir, "src.wav");
        var ogg = Path.Combine(_dir, "out.ogg");
        TestWav.WriteSine(wav, seconds: 0.25);
        WavToOggConverter.Encode(wav, ogg, WavToOggConverter.DefaultQuality);

        Assert.True(Duack.AudioDuration.TryRead(ogg, out var duration));
        Assert.Equal(0.25, duration.TotalSeconds, precision: 1);
    }
}
