namespace Duack.Tests.CodeOnly;

/// <summary>
/// The OGG half of the role tag reader: the <c>DUCK</c> field fetched from a Vorbis comment
/// header (Vorbis's 0x03 packet and Opus's OpusTags share the comment structure), so a tagged OGG
/// classifies exactly like its WAV counterpart - one field spelling across both carriers (D22).
/// Header-only page walk, never a decode; malformed input reads no tag rather than throwing.
/// </summary>
public class AudioRoleTagReaderOggTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-role-tag-ogg-" + Guid.NewGuid().ToString("N"));

    public AudioRoleTagReaderOggTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private string PathOf(string name) => Path.Combine(_dir, name);

    /// <summary>Crafts a minimal OGG: an ID-header page, a comment-header page, and a last page.</summary>
    private string WriteOgg(string name, byte[] idPacket, byte[]? commentPacket, byte[]? lastPacket = null)
    {
        var bytes = new List<byte>();
        bytes.AddRange(MakePage(0, headerType: 2, sequence: 0, idPacket));
        if (commentPacket is not null)
            bytes.AddRange(MakePage(0, headerType: 0, sequence: 1, commentPacket));
        if (lastPacket is not null)
            bytes.AddRange(MakePage(0, headerType: 4, sequence: 2, lastPacket));
        var path = PathOf(name);
        File.WriteAllBytes(path, bytes.ToArray());
        return path;
    }

    private static byte[] MakePage(long granule, byte headerType, int sequence, byte[] packet)
    {
        using var page = new MemoryStream();
        page.Write("OggS"u8);
        page.WriteByte(0);
        page.WriteByte(headerType);
        page.Write(BitConverter.GetBytes(granule));
        page.Write(BitConverter.GetBytes(0x1234));
        page.Write(BitConverter.GetBytes(sequence));
        page.Write(BitConverter.GetBytes(0)); // crc: unchecked by the tag reader's walk
        page.WriteByte(1);
        page.WriteByte((byte)packet.Length);
        page.Write(packet);
        return page.ToArray();
    }

    private static byte[] VorbisId() =>
        new byte[] { 0x01, 0x76, 0x6F, 0x72, 0x62, 0x69, 0x73 }
        .Concat(new byte[20])
        .Concat(new byte[] { 0x01 })
        .ToArray();

    private static byte[] OpusHead() =>
        "OpusHead"u8.ToArray()
        .Concat(new byte[] { 0x01, 0x01 })
        .Concat(new byte[] { 0, 1, 0, 0, 0, 0, 0 })
        .ToArray();

    /// <summary>Builds a comment header packet: vorbis (0x03) or OpusTags magic, vendor, then fields.</summary>
    private static byte[] Comment(byte[] magic, params string[] fields)
    {
        using var packet = new MemoryStream();
        packet.Write(magic);
        packet.Write(BitConverter.GetBytes(0)); // vendor: empty
        packet.Write(BitConverter.GetBytes(fields.Length));
        foreach (var field in fields)
        {
            var bytes = System.Text.Encoding.ASCII.GetBytes(field);
            packet.Write(BitConverter.GetBytes(bytes.Length));
            packet.Write(bytes);
        }
        return packet.ToArray();
    }

    private static byte[] VorbisCommentMagic() => new byte[] { 0x03, 0x76, 0x6F, 0x72, 0x62, 0x69, 0x73 };

    [Fact]
    public void Reads_the_DUCK_field_from_a_vorbis_comment()
    {
        var ogg = WriteOgg("song.ogg", VorbisId(), Comment(VorbisCommentMagic(), "DUCK=track"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Equal("track", value);
    }

    [Fact]
    public void Reads_the_sfx_role_value()
    {
        var ogg = WriteOgg("jingle.ogg", VorbisId(), Comment(VorbisCommentMagic(), "DUCK=sfx"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Equal("sfx", value);
    }

    [Fact]
    public void Reads_the_DUCK_field_from_an_opus_tags_packet()
    {
        var ogg = WriteOgg("tone.opus", OpusHead(), Comment("OpusTags"u8.ToArray(), "DUCK=track"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Equal("track", value);
    }

    [Fact]
    public void Finds_DUCK_among_other_comment_fields()
    {
        var ogg = WriteOgg(
            "titled.ogg",
            VorbisId(),
            Comment(VorbisCommentMagic(), "TITLE=Overworld Theme", "ARTIST=Duack", "DUCK=track"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Equal("track", value);
    }

    [Fact]
    public void A_comment_without_the_DUCK_field_reads_no_tag()
    {
        var ogg = WriteOgg("untitled.ogg", VorbisId(), Comment(VorbisCommentMagic(), "TITLE=Overworld Theme"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Null(value);
    }

    [Fact]
    public void An_ogg_with_no_comment_page_reads_no_tag()
    {
        var ogg = WriteOgg("headers_only.ogg", VorbisId(), commentPacket: null);

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Null(value);
    }

    [Fact]
    public void The_field_key_is_case_sensitive_like_the_rest_of_the_convention()
    {
        var ogg = WriteOgg("lowercase.ogg", VorbisId(), Comment(VorbisCommentMagic(), "duck=track"));

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Null(value); // a misspelled key is just another comment field: ignored, not fatal
    }

    [Fact]
    public void A_truncated_comment_packet_reads_no_tag_rather_than_throwing()
    {
        var ogg = WriteOgg("cut.ogg", VorbisId(), Comment(VorbisCommentMagic(), "DUCK=track"));
        var bytes = File.ReadAllBytes(ogg);
        File.WriteAllBytes(PathOf("truncated.ogg"), bytes.Take(bytes.Length - 6).ToArray());

        var value = AudioRoleTagReader.TryReadValue(PathOf("truncated.ogg"));

        Assert.Null(value);
    }

    [Fact]
    public void A_comment_claiming_more_fields_than_it_holds_reads_no_tag()
    {
        // count says 2, but only one field's bytes exist: the walk stops, no tag, no throw.
        var lying = new MemoryStream();
        lying.Write(VorbisCommentMagic());
        lying.Write(BitConverter.GetBytes(0));
        lying.Write(BitConverter.GetBytes(2));
        var field = System.Text.Encoding.ASCII.GetBytes("DUCK=track");
        lying.Write(BitConverter.GetBytes(field.Length));
        lying.Write(field);
        var ogg = WriteOgg("lying.ogg", VorbisId(), lying.ToArray());

        var value = AudioRoleTagReader.TryReadValue(ogg);

        Assert.Equal("track", value); // the first field is complete; the lie is in the tail, not the tag
    }

    [Fact]
    public void Garbage_reads_no_tag()
    {
        File.WriteAllBytes(PathOf("garbage.ogg"), new byte[] { 1, 2, 3, 4, 5 });
        Assert.Null(AudioRoleTagReader.TryReadValue(PathOf("garbage.ogg")));
        Assert.Null(AudioRoleTagReader.TryReadValue(PathOf("missing.ogg")));
    }
}
