namespace Duack.Tests.CodeOnly;

/// <summary>
/// The RIFF LIST/INFO half of the role tag reader: the <c>DUACK</c> field fetched from a WAV's
/// metadata chunk, pure header walking, never a decode. Malformed input reads no tag rather than
/// throwing; the reader returns the raw value (role resolution, reserved-value warnings, and the
/// unknown-value rule are the scanner's job).
/// </summary>
public class AudioRoleTagReaderWavTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-role-tag-" + Guid.NewGuid().ToString("N"));

    public AudioRoleTagReaderWavTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private string PathOf(string name) => Path.Combine(_dir, name);

    /// <summary>
    /// Crafts a WAV with a LIST/INFO chunk holding a DUACK field, with the chunk order the caller
    /// wants (editors append metadata after audio; stream rippers put it first - both must work).
    /// </summary>
    private string WriteTaggedWav(string name, string? tagValue, bool listFirst = false, string listType = "INFO", string? fieldId = null)
    {
        var listBody = new MemoryStream();
        listBody.Write(System.Text.Encoding.ASCII.GetBytes(listType));
        fieldId ??= AudioRoleTag.FieldName; // the spec's field id, never a re-typed literal (D22)
        if (tagValue is not null)
        {
            listBody.Write(System.Text.Encoding.ASCII.GetBytes(fieldId));
            var valueBytes = System.Text.Encoding.ASCII.GetBytes(tagValue);
            listBody.Write(BitConverter.GetBytes(valueBytes.Length));
            listBody.Write(valueBytes);
            if (valueBytes.Length % 2 == 1)
                listBody.WriteByte(0); // odd sub-chunk data gets a pad byte
        }

        using var writer = new BinaryWriter(File.Create(PathOf(name)));
        var listBodyBytes = listBody.ToArray();

        Action writeList = () =>
        {
            writer.Write("LIST"u8);
            writer.Write(listBodyBytes.Length);
            writer.Write(listBodyBytes);
        };
        Action writeAudio = () =>
        {
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(8000);
            writer.Write(16000);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(0);
        };
        Action writeHeader = () =>
        {
            writer.Write("RIFF"u8);
            writer.Write(0); // patched below
            writer.Write("WAVE"u8);
        };

        writeHeader();
        if (listFirst) { writeList(); writeAudio(); } else { writeAudio(); writeList(); }

        writer.Flush();
        var riffSize = (int)writer.BaseStream.Length - 8;
        writer.Seek(4, SeekOrigin.Begin);
        writer.Write(riffSize);
        return PathOf(name);
    }

    [Fact]
    public void Reads_the_DUCK_field_from_a_trailing_LIST_chunk()
    {
        var wav = WriteTaggedWav("battle.wav", "track");

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Equal("track", value);
    }

    [Fact]
    public void Reads_the_sfx_role_value()
    {
        var wav = WriteTaggedWav("jingle.wav", "sfx");

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Equal("sfx", value);
    }

    [Fact]
    public void Reads_the_field_when_the_LIST_chunk_comes_first()
    {
        var wav = WriteTaggedWav("ripped.wav", "track", listFirst: true);

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Equal("track", value);
    }

    [Fact]
    public void A_wav_without_a_LIST_chunk_reads_no_tag()
    {
        var wav = WriteTaggedWav("plain.wav", tagValue: null);

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Null(value);
    }

    [Theory]
    [InlineData("adtl")] // a LIST chunk, but not INFO
    [InlineData("INFO")]  // INFO, but no DUACK sub-chunk inside
    public void A_LIST_chunk_without_a_DUCK_INFO_field_reads_no_tag(string listType)
    {
        var wav = WriteTaggedWav("other.wav", tagValue: null, listType: listType);

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Null(value);
    }

    [Fact]
    public void The_field_id_is_case_sensitive()
    {
        var wav = WriteTaggedWav("lowercase.wav", "track", fieldId: "duck");

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Null(value); // the whole convention is case-sensitive: sfx/Tracks, lowercase extensions
    }

    [Fact]
    public void A_truncated_LIST_size_reads_no_tag_rather_than_throwing()
    {
        var wav = WriteTaggedWav("cut.wav", "track");
        var bytes = File.ReadAllBytes(wav);
        File.WriteAllBytes(PathOf("truncated.wav"), bytes.Take(bytes.Length - 4).ToArray());

        var value = AudioRoleTagReader.TryReadValue(PathOf("truncated.wav"));

        Assert.Null(value);
    }

    [Fact]
    public void Garbage_and_empty_files_read_no_tag()
    {
        Assert.Null(AudioRoleTagReader.TryReadValue(PathOf("empty.wav"))); // missing file
        File.WriteAllBytes(PathOf("garbage.wav"), new byte[] { 1, 2, 3, 4, 5 });
        Assert.Null(AudioRoleTagReader.TryReadValue(PathOf("garbage.wav")));
    }

    [Fact]
    public void The_reserved_spatial_value_is_fetched_verbatim()
    {
        // The reader stays a fetch: the reserved value comes back as-is so the
        // scanner can warn and classify by directory (the tolerance fixture's input).
        var wav = WriteTaggedWav("ambient.wav", "spatial");

        var value = AudioRoleTagReader.TryReadValue(wav);

        Assert.Equal("spatial", value);
        Assert.False(AudioRoleTag.Parse(value, out _)); // recognized by the spec, honored by nothing
    }
}
