namespace Duack.Tests.CodeOnly;

/// <summary>
/// Scan classification honors the DUCK role tag: a tagged file classifies as its role
/// wherever it sits, provenance and physical path ride the manifest's entries map, and an untagged
/// fixture scans exactly as before. Reserved and unknown values warn and fall back to the
/// directory; conflicting roles for one cue warn and never fail.
/// </summary>
public class AudioLibraryScanClassificationTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-scan-classify-" + Guid.NewGuid().ToString("N"));

    public AudioLibraryScanClassificationTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    /// <summary>Crafts a WAV with a DUCK role tag in its LIST/INFO chunk.</summary>
    private string WriteTaggedWav(params string[] path)
    {
        var full = Path.Combine(new[] { _dir }.Concat(path).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        const int data = 4;
        using var writer = new BinaryWriter(File.Create(full));
        var tag = System.Text.Encoding.ASCII.GetBytes("track");
        var listBody = new MemoryStream();
        listBody.Write("INFO"u8);
        listBody.Write(System.Text.Encoding.ASCII.GetBytes(AudioRoleTag.FieldName));
        listBody.Write(BitConverter.GetBytes(tag.Length));
        listBody.Write(tag);
        var list = listBody.ToArray();

        writer.Write("RIFF"u8);
        writer.Write(36 + data + 8 + list.Length);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(8000);
        writer.Write(16000);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(data);
        writer.Write(new byte[data]);
        writer.Write("LIST"u8);
        writer.Write(list.Length);
        writer.Write(list);
        return full;
    }

    private static AudioLibrary ScanWithWarnings(string root, out List<string> warnings)
    {
        warnings = new List<string>();
        return AudioLibrary.ScanDirectory(root, warnings);
    }

    [Fact]
    public void A_track_tagged_wav_in_sfx_classifies_as_a_track()
    {
        WriteTaggedWav("SFX", "battle.wav");

        var library = AudioLibrary.ScanDirectory(_dir);

        Assert.True(library.IsTrack("battle"));
        Assert.False(library.IsSfx("battle"));
        Assert.Contains("battle", library.Tracks);
        Assert.DoesNotContain("battle", library.Sfx);
    }

    [Fact]
    public void An_sfx_tagged_wav_in_tracks_classifies_as_sfx_symmetrically()
    {
        WriteWavWithRole(Path.Combine(_dir, "Tracks", "jingle.wav"), "sfx");

        var library = ScanWithWarnings(_dir, out var warnings);

        Assert.True(library.IsSfx("jingle"));
        Assert.False(library.IsTrack("jingle"));
        Assert.DoesNotContain("jingle", library.Tracks);
        Assert.Empty(warnings); // a symmetric resolution is not a conflict

        var manifest = library.ToManifest();
        Assert.NotNull(manifest.Entries);
        var entry = manifest.Entries!["jingle"];
        Assert.Equal(AudioRole.Sfx, entry.Role);
        Assert.Equal(ClassificationSource.Tag, entry.ClassifiedBy);
        Assert.Equal("Tracks/jingle.wav", entry.Path);

        Assert.Equal("Tracks/jingle.wav", library.CandidatePaths("jingle")[0]); // probed where it is
    }

    [Fact]
    public void The_scan_records_role_source_and_physical_path_for_the_tagged_cue()
    {
        WriteTaggedWav("SFX", "battle.wav");

        var manifest = AudioLibrary.ScanDirectory(_dir).ToManifest();

        Assert.NotNull(manifest.Entries);
        var entry = manifest.Entries!["battle"];
        Assert.Equal(AudioRole.Track, entry.Role);
        Assert.Equal(ClassificationSource.Tag, entry.ClassifiedBy);
        Assert.Equal("SFX/battle.wav", entry.Path);
    }

    [Fact]
    public void An_untagged_fixture_carries_directory_provenance_for_every_cue()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "SFX"));
        Directory.CreateDirectory(Path.Combine(_dir, "Tracks"));
        File.WriteAllBytes(Path.Combine(_dir, "SFX", "hit.wav"), new byte[44]);
        File.WriteAllBytes(Path.Combine(_dir, "Tracks", "overworld.ogg"), new byte[4]);

        var manifest = AudioLibrary.ScanDirectory(_dir).ToManifest();

        Assert.NotNull(manifest.Entries);
        var entries = manifest.Entries!;
        Assert.Equal(ClassificationSource.Directory, entries["hit"].ClassifiedBy);
        Assert.Equal("SFX/hit.wav", entries["hit"].Path);
        Assert.Equal(AudioRole.Sfx, entries["hit"].Role);
        Assert.Equal(ClassificationSource.Directory, entries["overworld"].ClassifiedBy);
        Assert.Equal("Tracks/overworld.ogg", entries["overworld"].Path);
        Assert.Equal(AudioRole.Track, entries["overworld"].Role);
    }

    [Fact]
    public void The_reserved_spatial_value_warns_and_classifies_by_directory()
    {
        var wav = WriteTaggedWav("SFX", "ambient.wav");
        File.WriteAllBytes(wav, File.ReadAllBytes(wav)); // keep the file as crafted

        // Retag with the reserved value: rewrite the LIST body's value in place is fiddly;
        // craft directly instead.
        var full = Path.Combine(_dir, "SFX", "reserved.wav");
        WriteWavWithRole(full, AudioRoleTag.SpatialValue);
        var library = ScanWithWarnings(_dir, out var warnings);

        Assert.False(library.IsTrack("reserved")); // directory says sfx, the tag is honored by nothing
        Assert.True(library.IsSfx("reserved"));
        Assert.Contains(warnings, w => w.Contains("reserved") && w.Contains(AudioRoleTag.SpatialValue));
    }

    [Fact]
    public void An_unknown_value_warns_and_classifies_by_directory()
    {
        WriteWavWithRole(Path.Combine(_dir, "SFX", "weird.wav"), "vibe");

        var library = ScanWithWarnings(_dir, out var warnings);

        Assert.True(library.IsSfx("weird"));
        Assert.False(library.IsTrack("weird"));
        Assert.Contains(warnings, w => w.Contains("weird") && w.Contains("vibe"));
    }

    [Fact]
    public void A_cue_resolving_to_both_roles_warns_and_never_fails()
    {
        // The classic name split: the same cue on both sides, each file resolving to its own role.
        Directory.CreateDirectory(Path.Combine(_dir, "SFX"));
        Directory.CreateDirectory(Path.Combine(_dir, "Tracks"));
        File.WriteAllBytes(Path.Combine(_dir, "SFX", "battle.wav"), new byte[44]);
        File.WriteAllBytes(Path.Combine(_dir, "Tracks", "battle.wav"), new byte[44]);

        var library = ScanWithWarnings(_dir, out var warnings);

        Assert.Contains("battle", library.Sfx);     // both sides keep their sets (existing behavior)
        Assert.Contains("battle", library.Tracks);
        Assert.Contains(warnings, w => w.Contains("battle") && w.Contains("both roles")); // and the scan said so
    }

    [Fact]
    public void The_manifest_round_trips_entries()
    {
        WriteTaggedWav("SFX", "battle.wav");

        var manifest = AudioLibrary.ScanDirectory(_dir).ToManifest();
        var json = AudioLibraryManifestJson.Serialize(manifest);
        var parsed = AudioLibraryManifestJson.Deserialize(json);

        Assert.Equal(AudioLibraryManifest.CurrentSchemaVersion, parsed.SchemaVersion);
        Assert.NotNull(parsed.Entries);
        var entry = parsed.Entries!["battle"];
        Assert.Equal(AudioRole.Track, entry.Role);
        Assert.Equal(ClassificationSource.Tag, entry.ClassifiedBy);
        Assert.Equal("SFX/battle.wav", entry.Path);
    }

    [Fact]
    public void A_version_1_manifest_still_loads()
    {
        const string version1 =
            """
            {
              "schema_version": 1,
              "sfx": ["hit"],
              "tracks": ["overworld"]
            }
            """;

        var parsed = AudioLibraryManifestJson.Deserialize(version1);
        var library = AudioLibrary.FromManifest(parsed);

        Assert.Equal(1, parsed.SchemaVersion); // preserved, not silently upgraded on load
        Assert.NotNull(parsed.Entries); // the initializer's empty table, not a null
        Assert.Empty(parsed.Entries!);
        Assert.True(library.IsSfx("hit"));
        Assert.True(library.IsTrack("overworld"));
    }

    [Fact]
    public void FromManifest_rebuilds_entries_alongside_the_sets()
    {
        var manifest = AudioLibrary.ScanDirectory(WriteTaggedWav("SFX", "battle.wav") is not null
            ? _dir
            : _dir).ToManifest();

        var library = AudioLibrary.FromManifest(manifest);

        Assert.True(library.IsTrack("battle"));
    }

    [Fact]
    public void A_scan_of_the_empty_root_stays_empty_and_warningless()
    {
        var library = ScanWithWarnings(_dir, out var warnings);

        Assert.Empty(library.Sfx);
        Assert.Empty(library.Tracks);
        Assert.Empty(warnings);
    }

    private void WriteWavWithRole(string full, string role)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var writer = new BinaryWriter(File.Create(full));
        var tag = System.Text.Encoding.ASCII.GetBytes(role);
        var listBody = new MemoryStream();
        listBody.Write("INFO"u8);
        listBody.Write(System.Text.Encoding.ASCII.GetBytes(AudioRoleTag.FieldName));
        listBody.Write(BitConverter.GetBytes(tag.Length));
        listBody.Write(tag);
        var list = listBody.ToArray();

        writer.Write("RIFF"u8);
        writer.Write(36 + 4 + 8 + list.Length);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(8000);
        writer.Write(16000);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(4);
        writer.Write(new byte[4]);
        writer.Write("LIST"u8);
        writer.Write(list.Length);
        writer.Write(list);
    }
}
