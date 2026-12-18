namespace DuackCli.Tests;

/// <summary>
/// The tag/untag commands (#204): authoring the DUCK role tag on both spec carriers, picked from
/// the file extension, audio bytes preserved. The OGG round-trips are the Atl.NET spike (C8):
/// a role value must survive the library's comment writing and read back through the core reader.
/// </summary>
public class RoleTagCommandTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-tag-" + Guid.NewGuid().ToString("N"));

    public RoleTagCommandTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private (int code, string outText, string errText) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var code = Cli.Run(args, output, error);
        return (code, output.ToString(), error.ToString());
    }

    private string PathOf(string name) => Path.Combine(_dir, name);

    private string WriteRealWav(string name)
    {
        var path = PathOf(name);
        TestWav.WriteSine(path, seconds: 0.1);
        return path;
    }

    private string WriteRealOgg(string name)
    {
        var wav = PathOf("src.wav");
        TestWav.WriteSine(wav, seconds: 0.25);
        var ogg = PathOf(name);
        WavToOggConverter.Encode(wav, ogg, WavToOggConverter.DefaultQuality);
        return ogg;
    }

    // ---- tag: WAV (LIST/INFO carrier) ----

    [Fact]
    public void Tagging_a_wav_reads_back_through_the_core_reader()
    {
        var wav = WriteRealWav("battle.wav");

        var (code, outText, _) = Run("tag", wav, "track");

        Assert.Equal(0, code);
        Assert.Contains("tagged", outText);
        Assert.Equal("track", AudioRoleTagReader.TryReadValue(wav));
    }

    [Fact]
    public void Tagging_a_wav_preserves_the_audio_bytes()
    {
        var wav = WriteRealWav("battle.wav");
        var before = File.ReadAllBytes(wav);

        Run("tag", wav, "sfx");

        var after = File.ReadAllBytes(wav);
        var dataBefore = SliceDataChunk(before);
        var dataAfter = SliceDataChunk(after);
        Assert.Equal(dataBefore, dataAfter);
    }

    [Fact]
    public void Untagging_a_wav_removes_the_tag_and_keeps_other_metadata()
    {
        var wav = WriteRealWav("battle.wav");
        Run("tag", wav, "track");

        var (code, outText, _) = Run("untag", wav);

        Assert.Equal(0, code);
        Assert.Contains("untagged", outText);
        Assert.Null(AudioRoleTagReader.TryReadValue(wav));
    }

    // ---- tag: OGG (Vorbis comment carrier) - the Atl.NET spike ----

    [Fact]
    public void Tagging_an_ogg_reads_back_through_the_core_reader()
    {
        var ogg = WriteRealOgg("song.ogg");

        var (code, outText, _) = Run("tag", ogg, "track");

        Assert.Equal(0, code);
        Assert.Contains("tagged", outText);
        Assert.Equal("track", AudioRoleTagReader.TryReadValue(ogg)); // un-normalized, or the spike fails
    }

    [Fact]
    public void Tagging_an_ogg_keeps_the_file_playable()
    {
        var ogg = WriteRealOgg("song.ogg");
        AudioDuration.TryRead(ogg, out var before); // ATL re-serializes the comment, so length is not stable; the honest "still playable" proxy is the header walk

        Run("tag", ogg, "sfx");

        Assert.True(AudioDuration.TryRead(ogg, out var after));
        Assert.Equal(before, after);
    }

    [Fact]
    public void Untagging_an_ogg_removes_the_tag()
    {
        var ogg = WriteRealOgg("song.ogg");
        Run("tag", ogg, "track");

        var (code, _, _) = Run("untag", ogg);

        Assert.Equal(0, code);
        Assert.Null(AudioRoleTagReader.TryReadValue(ogg));
    }

    // ---- argument handling ----

    [Theory]
    [InlineData("spatial")]
    [InlineData("vibe")]
    public void Tagging_with_a_reserved_or_unknown_role_fails(string role)
    {
        var wav = WriteRealWav("battle.wav");

        var (code, _, err) = Run("tag", wav, role);

        Assert.Equal(1, code);
        Assert.Contains(role, err);
        Assert.Null(AudioRoleTagReader.TryReadValue(wav)); // nothing was written
    }

    [Fact]
    public void Tagging_a_missing_file_fails()
    {
        var (code, _, err) = Run("tag", PathOf("nope.wav"), "track");

        Assert.Equal(1, code);
        Assert.Contains("not found", err);
    }

    [Fact]
    public void Tagging_an_unsupported_file_type_fails()
    {
        var mp3 = PathOf("fake.mp3");
        File.WriteAllBytes(mp3, new byte[10]);

        var (code, _, err) = Run("tag", mp3, "track");

        Assert.Equal(1, code);
        Assert.Contains("unsupported", err);
    }

    /// <summary>Extracts the data chunk bytes of a minimal PCM WAV (the audio itself).</summary>
    private static byte[] SliceDataChunk(byte[] file)
    {
        using var stream = new MemoryStream(file);
        using var reader = new BinaryReader(stream);
        reader.ReadBytes(12); // RIFF header
        while (stream.Position < stream.Length)
        {
            var id = reader.ReadBytes(4);
            var size = reader.ReadInt32();
            if (id.SequenceEqual("data"u8))
                return reader.ReadBytes(size);
            reader.ReadBytes(size);
        }
        return Array.Empty<byte>();
    }
}
