using System;
using System.IO;

namespace Duack;

/// <summary>
/// Header-arithmetic duration reading (moved core-ward from the CLI in #207 so the ScanReport
/// component can surface long-SFX findings to code-only consumers, per C9): the container's own
/// numbers (WAV chunk sizes, OGG page granule positions) answer how long a file is, without
/// decoding a single sample. A file whose headers cannot be walked reads no duration - the caller
/// warns about nothing rather than guessing. Pure BCL, a read: the core reads, the CLI writes (C3).
/// </summary>
public static class AudioDuration
{
    /// <summary>
    /// The scan warning threshold: audio in <c>SFX/</c> running at least this long is almost
    /// certainly a misfiled music track (or a long ambience loop, which is legitimate - the
    /// warning only ever warns, never reclassifies).
    /// </summary>
    public static readonly TimeSpan SfxDurationWarningThreshold = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Reads the duration of a WAV, OGG Vorbis or OGG Opus file from its headers. Returns false for
    /// any other container or a file whose headers cannot be walked; <paramref name="duration"/> is
    /// then zero.
    /// </summary>
    public static bool TryRead(string path, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return false;

        try
        {
            using var stream = File.OpenRead(path);
            Span<byte> magic = stackalloc byte[4];
            if (stream.Read(magic) < 4)
                return false;

            if (magic.SequenceEqual("RIFF"u8))
                return TryReadWav(stream, out duration);
            if (magic.SequenceEqual("OggS"u8))
            {
                stream.Position = 0;
                return TryReadOgg(stream, out duration);
            }

            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool TryReadWav(FileStream stream, out TimeSpan duration)
    {
        // RIFF header (12 bytes) is already past "RIFF"; skip the size and "WAVE".
        Span<byte> header = stackalloc byte[8];
        // Loop-invariant scratch: both chunk fields read into slices of this one buffer
        // (CA2014 - no stackalloc inside a loop).
        Span<byte> fmtScratch = stackalloc byte[16];
        uint byteRate = 0;
        var haveFmt = false;
        var haveData = false;
        var dataSize = 0u;

        if (stream.Read(header) < 8 || !header.Slice(4).SequenceEqual("WAVE"u8))
        {
            duration = TimeSpan.Zero;
            return false;
        }

        while (stream.Read(header) == 8)
        {
            var chunkSize = BitConverter.ToUInt32(header.Slice(4));
            if (header.Slice(0, 4).SequenceEqual("fmt "u8))
            {
                var fmtLength = (int)Math.Min(chunkSize, (uint)fmtScratch.Length);
                var fmt = fmtScratch.Slice(0, fmtLength);
                if (fmt.Length == 0 || stream.Read(fmt) < fmt.Length)
                {
                    duration = TimeSpan.Zero;
                    return false;
                }
                byteRate = BitConverter.ToUInt32(fmt.Slice(8));
                haveFmt = byteRate > 0;
                var padding = (int)(chunkSize - fmt.Length);
                if (padding > 0)
                    stream.Seek(padding, SeekOrigin.Current);
            }
            else if (header.Slice(0, 4).SequenceEqual("data"u8))
            {
                dataSize = chunkSize;
                haveData = true;
                stream.Seek(chunkSize, SeekOrigin.Current);
            }
            else
            {
                stream.Seek(chunkSize, SeekOrigin.Current);
            }

            if (chunkSize % 2 == 1)
                stream.Seek(1, SeekOrigin.Current); // chunks are word-aligned
        }

        if (!haveFmt || !haveData)
        {
            duration = TimeSpan.Zero;
            return false;
        }

        duration = TimeSpan.FromSeconds((double)dataSize / byteRate);
        return true;
    }

    private static bool TryReadOgg(FileStream stream, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        var sampleRate = 0;      // Vorbis: samples per second
        var preSkip = 0;         // Opus: samples trimmed from the stream start, at 48 kHz
        var codec = OggCodec.None;
        long lastGranule = -1;
        Span<byte> pageHeader = stackalloc byte[27];
        Span<byte> segmentTable = stackalloc byte[255];
        // Loop-invariant scratch for the identification packet peek (CA2014 - no
        // stackalloc inside a loop).
        Span<byte> peekScratch = stackalloc byte[16];

        while (true)
        {
            var headerRead = stream.ReadAtLeast(pageHeader, 27, throwOnEndOfStream: false);
            if (headerRead == 0)
                break;                       // clean EOF after a complete last page
            if (headerRead < 27)
                return false;                // truncated mid-page: the last page never completed

            if (!pageHeader.Slice(0, 4).SequenceEqual("OggS"u8))
                return false;

            var granule = BitConverter.ToInt64(pageHeader.Slice(6));
            var segmentCount = pageHeader[26];
            if (stream.Read(segmentTable.Slice(0, segmentCount)) < segmentCount)
                return false;

            var bodyLength = 0;
            for (var i = 0; i < segmentCount; i++)
                bodyLength += segmentTable[i];

            if (codec == OggCodec.None)
            {
                var peekLength = Math.Min(bodyLength, peekScratch.Length);
                var peek = peekScratch.Slice(0, peekLength);
                var read = stream.Read(peek);
                if (read < peek.Length)
                    return false;
                if (!TryIdentify(peek, ref codec, ref sampleRate, ref preSkip))
                    return false;
                var rest = bodyLength - peek.Length;
                if (rest > 0)
                    stream.Seek(rest, SeekOrigin.Current);
            }
            else
            {
                stream.Seek(bodyLength, SeekOrigin.Current);
            }

            if (granule >= 0)
                lastGranule = granule;
        }

        if (codec == OggCodec.None || lastGranule < 0)
            return false;

        if (codec == OggCodec.Opus)
        {
            if (lastGranule < preSkip)
                return false;
            duration = TimeSpan.FromSeconds((lastGranule - (double)preSkip) / 48000.0);
            return true;
        }

        if (sampleRate <= 0)
            return false;
        duration = TimeSpan.FromSeconds(lastGranule / (double)sampleRate);
        return true;
    }

    private static bool TryIdentify(Span<byte> packet, ref OggCodec codec, ref int sampleRate, ref int preSkip)
    {
        if (packet.Length >= 16 && packet[0] == 0x01 && packet.Slice(1, 6).SequenceEqual("vorbis"u8))
        {
            // Identification header: 0x01 + "vorbis" + version(4) + channels(1) + sample rate(4).
            sampleRate = BitConverter.ToInt32(packet.Slice(12));
            codec = OggCodec.Vorbis;
            return true;
        }

        if (packet.Length >= 12 && packet.Slice(0, 8).SequenceEqual("OpusHead"u8))
        {
            // OpusHead: magic + version(1) + channels(1) + pre-skip(2), granules run at 48 kHz.
            preSkip = BitConverter.ToUInt16(packet.Slice(10));
            codec = OggCodec.Opus;
            return true;
        }

        return false;
    }

    private enum OggCodec
    {
        None,
        Vorbis,
        Opus,
    }
}
