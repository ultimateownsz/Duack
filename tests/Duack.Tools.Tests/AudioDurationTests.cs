namespace DuackCli.Tests;

/// <summary>
/// Header arithmetic for <see cref="AudioDuration"/>: synthetic containers crafted in-memory pin the
/// duration math (chunk sizes and granule positions, never decoded samples), plus one real encode
/// through <see cref="WavToOggConverter"/> to prove the parser reads a produced file.
/// </summary>
public class AudioDurationTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-duration-" + Guid.NewGuid().ToString("N"));

    public AudioDurationTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private string PathOf(string name) => Path.Combine(_dir, name);

    /// <summary>Crafts a minimal WAV: fmt chunk plus a zero-filled data chunk sized for the duration.</summary>
    private string WriteWav(string name, int sampleRate, int seconds)
    {
        const int bitsPerSample = 16;
        const int channels = 1;
        var byteRate = sampleRate * channels * bitsPerSample / 8;
        var dataSize = byteRate * seconds;

        using var writer = new BinaryWriter(File.Create(PathOf(name)));
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);            // PCM
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write((short)(channels * bitsPerSample / 8));
        writer.Write((short)bitsPerSample);
        writer.Write("data"u8);
        writer.Write(dataSize);
        writer.Write(new byte[dataSize]);
        return PathOf(name);
    }

    /// <summary>Crafts a minimal OGG stream: one ID-header page plus one last page carrying the granule.</summary>
    private string WriteOgg(string name, byte[] idPacket, byte codecPacketHeader, long lastGranule)
    {
        // ID page: single segment, the identification packet.
        var idPage = MakePage(granule: 0, headerType: 2, sequence: 0, idPacket);
        // Last page: header-only, no body, granule carries the stream end.
        var lastPage = MakePage(lastGranule, headerType: 4, sequence: 1, Array.Empty<byte>());
        File.WriteAllBytes(PathOf(name), idPage.Concat(lastPage).ToArray());
        return PathOf(name);
    }

    private static byte[] MakePage(long granule, byte headerType, int sequence, byte[] body)
    {
        using var page = new MemoryStream();
        page.Write("OggS"u8);
        page.WriteByte(0);                 // version
        page.WriteByte(headerType);
        page.Write(BitConverter.GetBytes(granule));
        page.Write(BitConverter.GetBytes(0x1234));   // serial
        page.Write(BitConverter.GetBytes(sequence));
        page.Write(BitConverter.GetBytes(0));        // crc (unchecked by the duration parser)
        page.WriteByte(1);                 // one segment
        page.WriteByte((byte)body.Length); // segment length
        page.Write(body);
        return page.ToArray();
    }

    private static byte[] VorbisId(int sampleRate) =>
        new byte[]
        {
            0x01, 0x76, 0x6F, 0x72, 0x62, 0x69, 0x73,   // 0x01 + "vorbis"
            0x00, 0x00, 0x00, 0x00,                     // version
            0x01,                                       // channels
        }
        .Concat(BitConverter.GetBytes(sampleRate))
        .Concat(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 })  // bitrate fields, block sizes
        .Concat(new byte[] { 0x01 })                    // framing bit
        .ToArray();

    private static byte[] OpusHead(ushort preSkip) =>
        new byte[]
        {
            0x4F, 0x70, 0x75, 0x73, 0x48, 0x65, 0x61, 0x64,  // "OpusHead"
            0x01,                                       // version
            0x01,                                       // channels
        }
        .Concat(BitConverter.GetBytes(preSkip))
        .Concat(new byte[] { 0, 0, 0, 0, 0 })           // sample rate field (informational), gain, mapping
        .ToArray();

    // ---- WAV ----

    [Fact]
    public void Wav_duration_comes_from_header_arithmetic()
    {
        var wav = WriteWav("ninety_five.wav", sampleRate: 8000, seconds: 95);

        var ok = AudioDuration.TryRead(wav, out var duration);

        Assert.True(ok);
        Assert.Equal(TimeSpan.FromSeconds(95), duration);
    }

    [Fact]
    public void Wav_duration_handles_a_short_file()
    {
        var wav = WriteWav("blip.wav", sampleRate: 8000, seconds: 2);

        var ok = AudioDuration.TryRead(wav, out var duration);

        Assert.True(ok);
        Assert.Equal(TimeSpan.FromSeconds(2), duration);
    }

    [Fact]
    public void Wav_duration_rejects_a_missing_fmt_or_data_chunk()
    {
        var riffOnly = PathOf("riff_only.wav");
        File.WriteAllBytes(riffOnly, "RIFF"u8.ToArray().Concat(new byte[] { 4, 0, 0, 0 }).Concat("WAVE"u8.ToArray()).ToArray());
        var empty = PathOf("empty.wav");
        File.WriteAllBytes(empty, Array.Empty<byte>());

        Assert.False(AudioDuration.TryRead(riffOnly, out _));
        Assert.False(AudioDuration.TryRead(empty, out _));
    }

    // ---- OGG (Vorbis and Opus share the page walk) ----

    [Fact]
    public void Vorbis_duration_comes_from_the_last_granule_over_the_sample_rate()
    {
        var ogg = WriteOgg("long_song.ogg", VorbisId(sampleRate: 8000), codecPacketHeader: 0x01, lastGranule: 8000 * 95);

        var ok = AudioDuration.TryRead(ogg, out var duration);

        Assert.True(ok);
        Assert.Equal(TimeSpan.FromSeconds(95), duration);
    }

    [Fact]
    public void Opus_duration_subtracts_the_pre_skip_at_48k()
    {
        const ushort preSkip = 312;
        var ogg = WriteOgg("long_tone.opus", OpusHead(preSkip), codecPacketHeader: 0x4F, lastGranule: 48000 * 95 + preSkip);

        var ok = AudioDuration.TryRead(ogg, out var duration);

        Assert.True(ok);
        Assert.Equal(95.0, duration.TotalSeconds, precision: 3);
    }

    [Fact]
    public void Ogg_duration_rejects_a_truncated_stream()
    {
        var ogg = WriteOgg("cut_off.ogg", VorbisId(sampleRate: 8000), codecPacketHeader: 0x01, lastGranule: 8000 * 95);
        var bytes = File.ReadAllBytes(ogg);
        File.WriteAllBytes(PathOf("truncated.ogg"), bytes.Take(bytes.Length - 10).ToArray());

        Assert.False(AudioDuration.TryRead(PathOf("truncated.ogg"), out _));
    }

    [Fact]
    public void A_real_encode_still_reads_a_duration()
    {
        var wav = PathOf("real.wav");
        TestWav.WriteSine(wav, seconds: 0.25);
        var ogg = PathOf("real.ogg");
        WavToOggConverter.Encode(wav, ogg, WavToOggConverter.DefaultQuality);

        var ok = AudioDuration.TryRead(ogg, out var duration);

        Assert.True(ok);
        Assert.InRange(duration.TotalSeconds, 0.05, 0.6);
    }
}
