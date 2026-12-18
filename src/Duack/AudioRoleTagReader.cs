using System;
using System.IO;
using System.Text;

namespace Duack;

/// <summary>
/// Reads the <see cref="AudioRoleTag.FieldName"/> (<c>DUACK</c>) role tag out of an audio file's
/// metadata - the WAV half rides the RIFF <c>LIST/INFO</c> chunk, the OGG half the Vorbis comment
/// header. A pure header walk (never a decode): the raw value comes back verbatim so the scanner
/// can resolve roles, warn on the reserved value, and honor the unknown-value rule. A file with no
/// tag - or one whose headers cannot be walked - reads <c>null</c> rather than throwing.
/// </summary>
public static class AudioRoleTagReader
{
    /// <summary>
    /// Fetches the raw role tag value from a WAV's <c>LIST/INFO</c> chunk, or <c>null</c> when the
    /// file carries no <see cref="AudioRoleTag.FieldName"/> field. The value is trimmed of a
    /// trailing NUL terminator; everything else comes back as written.
    /// </summary>
    public static string? TryReadValue(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return null;

        try
        {
            using var stream = File.OpenRead(path);
            Span<byte> magic = stackalloc byte[4];
            if (stream.Read(magic) < 4)
                return null;
            if (magic.SequenceEqual("RIFF"u8))
                return TryReadWavListInfo(stream);

            if (magic.SequenceEqual("OggS"u8))
                return TryReadOggComment(stream);

            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? TryReadWavListInfo(FileStream stream)
    {
        Span<byte> chunkHeader = stackalloc byte[8];
        if (stream.Read(chunkHeader) < 8 || !chunkHeader.Slice(4).SequenceEqual("WAVE"u8))
            return null;

        while (stream.Read(chunkHeader) == 8)
        {
            var chunkSize = BitConverter.ToUInt32(chunkHeader.Slice(4));
            var bodyEnd = stream.Position + chunkSize;
            if (bodyEnd > stream.Length)
                return null; // a chunk claiming data past EOF: no tag, no throw

            if (chunkHeader.Slice(0, 4).SequenceEqual("LIST"u8) && chunkSize >= 4)
            {
                var value = TryReadListBody(stream, chunkSize);
                if (value is not null)
                    return value;
            }

            // Skip to the exact chunk end regardless of how far the body walk got.
            stream.Position = bodyEnd;
            if (chunkSize % 2 == 1)
                stream.Seek(1, SeekOrigin.Current); // chunks are word-aligned
        }

        return null;
    }

    /// <summary>Walks one LIST chunk's sub-chunks looking for INFO + the DUACK field.</summary>
    private static string? TryReadListBody(FileStream stream, uint chunkSize)
    {
        Span<byte> listType = stackalloc byte[4];
        if (stream.Read(listType) < 4 || !listType.SequenceEqual("INFO"u8))
            return null; // the caller still needs to skip the rest of this chunk

        var remaining = chunkSize - 4;
        Span<byte> subHeader = stackalloc byte[8];
        while (remaining >= 8 && stream.Read(subHeader) == 8)
        {
            var fieldSize = BitConverter.ToUInt32(subHeader.Slice(4));
            remaining -= 8;

            if (subHeader.Slice(0, 4).SequenceEqual(AudioRoleTag.FieldNameUtf8) && fieldSize <= remaining)
            {
                var value = new byte[fieldSize];
                var read = stream.Read(value, 0, value.Length);
                if (read < value.Length)
                    return null; // truncated mid-field: no tag, no throw
                return Decode(value);
            }

            if (fieldSize > remaining)
                return null; // a sub-chunk claiming data past its LIST chunk: stop, no tag

            stream.Seek(fieldSize, SeekOrigin.Current);
            remaining -= fieldSize;
            if (fieldSize % 2 == 1 && remaining > 0)
            {
                stream.Seek(1, SeekOrigin.Current); // odd sub-chunk data is padded
                remaining -= 1;
            }
        }

        return null;
    }

    private static string Decode(byte[] value)
    {
        var text = Encoding.ASCII.GetString(value);
        return text.TrimEnd('\0');
    }

    /// <summary>
    /// The OGG half: walks the page headers to the comment header packet (Vorbis's 0x03 packet and
    /// Opus's OpusTags share the comment structure) and looks for the DUCK field among its
    /// "KEY=value" strings. Packets that span pages are skipped - header packets never do - and
    /// any malformed step reads no tag rather than throwing.
    /// </summary>
    private static string? TryReadOggComment(FileStream stream)
    {
        stream.Position = 0;
        Span<byte> pageHeader = stackalloc byte[27];
        Span<byte> segmentTable = stackalloc byte[255]; // CA2014: outside the page loop

        while (true)
        {
            var headerRead = stream.ReadAtLeast(pageHeader, 27, throwOnEndOfStream: false);
            if (headerRead == 0)
                return null; // clean EOF: no comment header was ever seen
            if (headerRead < 27 || !pageHeader.Slice(0, 4).SequenceEqual("OggS"u8))
                return null; // truncated or corrupt page: fail closed

            var segmentCount = pageHeader[26];
            if (stream.Read(segmentTable.Slice(0, segmentCount)) < segmentCount)
                return null;

            var value = TryReadCommentPacket(stream, segmentTable.Slice(0, segmentCount));
            if (value is not null)
                return value;
        }
    }

    /// <summary>Walks one page's packets looking for the comment header; skips spanning packets.</summary>
    private static string? TryReadCommentPacket(FileStream stream, Span<byte> segmentTable)
    {
        var bodyLength = 0;
        foreach (var segment in segmentTable)
        {
            bodyLength += segment;
            if (segment == 255)
                continue; // the packet continues into the next page: not a header packet

            var packet = TryReadCommentField(stream, bodyLength);
            if (packet is not null)
                return packet;
            bodyLength = 0;
        }

        if (bodyLength > 0)
            stream.Seek(bodyLength, SeekOrigin.Current); // a spanning packet's bytes in this page
        return null;
    }

    private static string? TryReadCommentField(FileStream stream, int packetLength)
    {
        Span<byte> magic = stackalloc byte[8];
        var magicRead = stream.ReadAtLeast(magic, 8, throwOnEndOfStream: false);
        if (magicRead < 8)
        {
            stream.Seek(packetLength - magicRead, SeekOrigin.Current);
            return null;
        }

        var isVorbisComment = magic[0] == 0x03 && magic.Slice(1, 6).SequenceEqual("vorbis"u8);
        var isOpusTags = magic.Slice(0, 8).SequenceEqual("OpusTags"u8);
        if (!isVorbisComment && !isOpusTags)
        {
            stream.Seek(packetLength - magicRead, SeekOrigin.Current);
            return null;
        }

        // The full packet is small and bounded (header packets are tens of bytes): read it whole.
        var packet = new byte[packetLength];
        stream.Seek(-magicRead, SeekOrigin.Current);
        if (stream.Read(packet, 0, packetLength) < packetLength)
            return null;

        return ParseComment(packet, isVorbisComment ? 7 : 8);
    }

    /// <summary>Parses the comment structure: vendor string, field count, then KEY=value fields.</summary>
    private static string? ParseComment(byte[] packet, int offset)
    {
        if (offset + 4 > packet.Length)
            return null;
        var vendorLength = BitConverter.ToUInt32(packet, offset);
        offset += 4;
        if (offset + vendorLength + 4 > packet.Length)
            return null;
        offset += (int)vendorLength;

        var fieldCount = BitConverter.ToUInt32(packet, offset);
        offset += 4;
        for (var i = 0; i < fieldCount; i++)
        {
            if (offset + 4 > packet.Length)
                return null; // a count lying about its fields: stop before the tag, no throw
            var fieldLength = BitConverter.ToUInt32(packet, offset);
            offset += 4;
            if (offset + fieldLength > packet.Length)
                return null;
            if (fieldLength > AudioRoleTag.FieldName.Length &&
                AsciiStartsWith(packet, offset, AudioRoleTag.FieldNameUtf8) &&
                packet[offset + AudioRoleTag.FieldName.Length] == (byte)'=')
            {
                var value = new byte[fieldLength - AudioRoleTag.FieldName.Length - 1];
                Array.Copy(packet, offset + AudioRoleTag.FieldName.Length + 1, value, 0, value.Length);
                return Encoding.ASCII.GetString(value).TrimEnd('\0');
            }
            offset += (int)fieldLength;
        }

        return null;
    }

    private static bool AsciiStartsWith(byte[] source, int offset, ReadOnlySpan<byte> prefix)
    {
        for (var i = 0; i < prefix.Length; i++)
        {
            if (source[offset + i] != prefix[i])
                return false;
        }
        return true;
    }
}
