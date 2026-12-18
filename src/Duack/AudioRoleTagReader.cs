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

            return null; // the OGG half (Vorbis comment) is the next box's reader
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
}
