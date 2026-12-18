namespace Duack.Tests.CodeOnly;

/// <summary>
/// CandidatePaths honors the scan's classification: a cue classified by tag probes its recorded
/// physical path first (the file's actual location, wherever its role would conventionally look),
/// with the convention probes kept as fallback. Untagged cues probe exactly as before - same
/// order, no reordering from the entries map.
/// </summary>
public class CandidatePathsRoleTagTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-candidates-" + Guid.NewGuid().ToString("N"));

    public CandidatePathsRoleTagTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private void WriteTaggedWav(params string[] path)
    {
        var full = Path.Combine(new[] { _dir }.Concat(path).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var writer = new BinaryWriter(File.Create(full));
        var tag = System.Text.Encoding.ASCII.GetBytes("track");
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

    [Fact]
    public void A_track_tagged_cue_in_sfx_probes_its_physical_path_first()
    {
        WriteTaggedWav("SFX", "battle.wav");

        var paths = AudioLibrary.ScanDirectory(_dir).CandidatePaths("battle");

        Assert.Equal("SFX/battle.wav", paths[0]);                      // where the file actually is
        Assert.Contains("Tracks/battle.ogg", paths);                  // the convention fallback stays
        Assert.Contains("Tracks/battle.wav", paths);
        Assert.Equal("battle.ogg", paths[^2]);                        // and the legacy flat tail, unchanged
        Assert.Equal("battle.wav", paths[^1]);
    }

    [Fact]
    public void An_untagged_sfx_cue_probes_exactly_as_before()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "SFX"));
        File.WriteAllBytes(Path.Combine(_dir, "SFX", "hit.wav"), new byte[44]);
        File.WriteAllBytes(Path.Combine(_dir, "SFX", "hit.ogg"), new byte[4]);

        var paths = AudioLibrary.ScanDirectory(_dir).CandidatePaths("hit");

        Assert.Equal(new[] { "SFX/hit.wav", "SFX/hit.ogg", "hit.ogg", "hit.wav" }, paths);
    }

    [Fact]
    public void An_untagged_track_cue_probes_exactly_as_before()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "Tracks"));
        File.WriteAllBytes(Path.Combine(_dir, "Tracks", "overworld.wav"), new byte[44]);
        File.WriteAllBytes(Path.Combine(_dir, "Tracks", "overworld.ogg"), new byte[4]);

        var paths = AudioLibrary.ScanDirectory(_dir).CandidatePaths("overworld");

        Assert.Equal(new[] { "Tracks/overworld.ogg", "Tracks/overworld.wav", "overworld.ogg", "overworld.wav" }, paths);
    }

    [Fact]
    public void A_manifest_rebuilt_library_probes_the_physical_path()
    {
        // The web head's shape: no directory walk, everything from the manifest.
        WriteTaggedWav("SFX", "battle.wav");
        var manifest = AudioLibrary.ScanDirectory(_dir).ToManifest();
        var library = AudioLibrary.FromManifest(manifest);

        Assert.True(library.IsTrack("battle"));
        Assert.Equal("SFX/battle.wav", library.CandidatePaths("battle")[0]);
    }

    [Fact]
    public void The_pinned_metric_tagged_wavs_in_sfx_classify_as_tracks_and_probe_their_files()
    {
        // The initiative's pinned metric, enforced headless: a tagged WAV sitting in SFX/ ends up
        // a track cue whose candidate paths reach the physical file - classification and probing
        // in one fixture.
        WriteTaggedWav("SFX", "battle.wav");
        WriteTaggedWav("SFX", "menu_theme.wav");

        var library = AudioLibrary.ScanDirectory(_dir);

        foreach (var cue in new[] { "battle", "menu_theme" })
        {
            Assert.True(library.IsTrack(cue));
            Assert.Equal("SFX/" + cue + ".wav", library.CandidatePaths(cue)[0]);
        }
    }

    [Fact]
    public void An_unknown_cue_probes_both_sides_and_the_flat_layout()
    {
        var library = AudioLibrary.FromFiles(Array.Empty<string>());

        var paths = library.CandidatePaths("mystery");

        Assert.Equal(
            new[] { "SFX/mystery.wav", "SFX/mystery.ogg", "Tracks/mystery.ogg", "Tracks/mystery.wav", "mystery.ogg", "mystery.wav" },
            paths);
    }
}
