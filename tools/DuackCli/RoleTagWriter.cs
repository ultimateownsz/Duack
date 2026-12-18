using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ATL;
using Duack;

namespace DuackCli;

/// <summary>
/// Authoring half of the DUCK role tag (#204): writes or removes the <c>DUCK</c> field on both spec
/// carriers, picked from the file extension. The OGG half goes through Atl.NET's Vorbis comment
/// writing (MIT, tools-only per C8); the WAV half edits the RIFF <c>LIST/INFO</c> chunk by hand,
/// because Atl.NET silently drops field ids it has no built-in mapping for (D30). Audio bytes are
/// preserved: only the metadata changes.
/// </summary>
public static class RoleTagWriter
{
    /// <summary>Writes the role tag to a WAV or OGG file. Returns null on success, an error message otherwise.</summary>
    public static string? TryTag(string path, string role)
    {
        if (!AudioRoleTag.Parse(role, out _))
            return $"'{role}' is not a role the spec honors (loadable: track, sfx; '{AudioRoleTag.SpatialValue}' is reserved).";

        return IsWav(path)
            ? RewriteWav(path, role)
            : TagWithAtl(path, role);
    }

    /// <summary>Removes the role tag from a WAV or OGG file. Returns null on success, an error message otherwise.</summary>
    public static string? TryUntag(string path)
    {
        return IsWav(path)
            ? RewriteWav(path, null)
            : UntagWithAtl(path);
    }

    private static bool IsWav(string path)
        => path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase);

    // ---- WAV: hand-rolled LIST/INFO editing (Atl.NET drops unknown INFO field ids, D30) ----

    /// <summary>Rewrites the DUCK field of a WAV's LIST/INFO chunk; a null role removes it.</summary>
    private static string? RewriteWav(string path, string? role)
    {
        byte[] file;
        try
        {
            file = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"could not read the file: {path}";
        }

        if (file.Length < 12 || !file.AsSpan(0, 4).SequenceEqual("RIFF"u8) || !file.AsSpan(8, 4).SequenceEqual("WAVE"u8))
            return $"could not read the file's metadata: {path}";

        var rebuilt = RebuildChunks(file, role);
        if (rebuilt is null)
            return $"could not read the file's metadata: {path}";

        BinaryPrimitives.WriteUInt32LittleEndian(rebuilt.AsSpan(4), (uint)(rebuilt.Length - 8));
        return WriteAtomically(path, rebuilt);
    }

    /// <summary>
    /// Rebuilds the RIFF body with the DUCK sub-chunk set to <paramref name="role"/> (or dropped when
    /// null). Returns null when the chunk walk hits corruption the writer refuses to paper over.
    /// </summary>
    private static byte[]? RebuildChunks(byte[] file, string? role)
    {
        using var output = new MemoryStream();
        output.Write(file, 0, 12); // RIFF header, size fixed up by the caller

        var position = 12;
        var sawInfo = false;
        while (position < file.Length)
        {
            if (position + 8 > file.Length)
                return null; // a chunk header running past EOF

            var chunkId = file.AsSpan(position, 4);
            var chunkSize = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(position + 4));
            if (chunkSize < 0 || position + 8 + chunkSize > file.Length)
                return null; // a chunk claiming data past EOF

            var bodyStart = position + 8;
            var padded = chunkSize + (chunkSize % 2); // chunks are word-aligned

            if (chunkId.SequenceEqual("LIST"u8) && chunkSize >= 4 && file.AsSpan(bodyStart, 4).SequenceEqual("INFO"u8))
            {
                sawInfo = true;
                var fields = ParseInfoFields(file, bodyStart + 4, chunkSize - 4);
                if (fields is null)
                    return null;

                fields.RemoveAll(f => f.Id.SequenceEqual(AudioRoleTag.FieldNameUtf8));
                if (role is not null)
                    fields.Add(new InfoField(AudioRoleTag.FieldNameUtf8.ToArray(), Encoding.ASCII.GetBytes(role)));

                if (fields.Count > 0)
                    WriteListChunk(output, fields);
                // an INFO list emptied by untagging disappears entirely
            }
            else
            {
                output.Write(file, position, 8 + padded);
            }

            position += 8 + padded;
        }

        if (role is not null && !sawInfo)
            WriteListChunk(output, new List<InfoField> { new(AudioRoleTag.FieldNameUtf8.ToArray(), Encoding.ASCII.GetBytes(role)) });

        return output.ToArray();
    }

    private readonly record struct InfoField(byte[] Id, byte[] Data);

    /// <summary>Walks a LIST/INFO body's sub-chunks; null when the walk hits corruption.</summary>
    private static List<InfoField>? ParseInfoFields(byte[] file, int start, int length)
    {
        var fields = new List<InfoField>();
        var position = start;
        var end = start + length;
        while (position < end)
        {
            if (position + 8 > end)
                return null; // a sub-chunk header running past its LIST chunk

            var fieldSize = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(position + 4));
            if (fieldSize < 0 || position + 8 + fieldSize > end)
                return null; // a sub-chunk claiming data past its LIST chunk

            fields.Add(new InfoField(file[position..(position + 4)], file[(position + 8)..(position + 8 + fieldSize)]));
            position += 8 + fieldSize + (fieldSize % 2); // odd sub-chunk data is padded
        }

        return fields;
    }

    private static void WriteListChunk(MemoryStream output, List<InfoField> fields)
    {
        using var body = new MemoryStream();
        body.Write("INFO"u8);
        Span<byte> size = stackalloc byte[4]; // CA2014: hoisted, never inside the field loop
        foreach (var field in fields)
        {
            body.Write(field.Id);
            BinaryPrimitives.WriteInt32LittleEndian(size, field.Data.Length);
            body.Write(size);
            body.Write(field.Data);
            if (field.Data.Length % 2 == 1)
                body.WriteByte(0); // odd sub-chunk data is padded
        }

        output.Write("LIST"u8);
        Span<byte> chunkSize = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(chunkSize, (int)body.Length);
        output.Write(chunkSize);
        body.Position = 0;
        body.CopyTo(output);
    }

    private static string? WriteAtomically(string path, byte[] contents)
    {
        try
        {
            var temp = path + ".duack-tmp";
            File.WriteAllBytes(temp, contents);
            File.Move(temp, path, overwrite: true);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"could not write the file's metadata: {path}";
        }
    }

    // ---- OGG: Atl.NET Vorbis comment writing (the C8 spike) ----

    private static string? TagWithAtl(string path, string role)
    {
        var track = new Track(path);
        if (track.AudioFormat is null)
            return $"could not read the file's metadata: {path}";
        track.AdditionalFields[AudioRoleTag.FieldName] = role;
        track.Save();
        return null;
    }

    private static string? UntagWithAtl(string path)
    {
        var track = new Track(path);
        if (track.AudioFormat is null)
            return $"could not read the file's metadata: {path}";
        if (!track.AdditionalFields.ContainsKey(AudioRoleTag.FieldName))
            return null; // already untagged: removing nothing is a success
        track.AdditionalFields.Remove(AudioRoleTag.FieldName);
        track.Save();
        return null;
    }
}
