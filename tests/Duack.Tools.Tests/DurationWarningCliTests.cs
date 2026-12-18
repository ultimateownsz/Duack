namespace DuackCli.Tests;

/// <summary>
/// The duration warning in <c>duackcli scan</c>: minute-long audio sitting in <c>SFX/</c> warns
/// (the misfiled-music gap), the threshold is a named constant, and the warnings never change the
/// manifest or the cue sets (caveat C1).
/// </summary>
public class DurationWarningCliTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-cli-warn-" + Guid.NewGuid().ToString("N"));

    public DurationWarningCliTests() => Directory.CreateDirectory(_dir);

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

    private string Path2(params string[] parts) => Path.Combine(new[] { _dir }.Concat(parts).ToArray());

    /// <summary>Crafts a WAV whose header declares the duration (the scan never decodes it).</summary>
    private void WriteLongWav(string relativePath, int seconds)
    {
        const int sampleRate = 8000;
        const int byteRate = sampleRate * 2;
        var dataSize = byteRate * seconds;
        var full = Path2(relativePath.Split('/'));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var writer = new BinaryWriter(File.Create(full));
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataSize);
        writer.Write(new byte[dataSize]);
    }

    [Fact]
    public void Scan_warns_on_a_minute_long_wav_in_sfx()
    {
        Directory.CreateDirectory(Path2("SFX"));
        WriteLongWav("SFX/battle.wav", seconds: 95);

        var (code, _, err) = Run("scan", _dir);

        Assert.Equal(0, code); // a warning never fails the scan
        Assert.Contains("warning: SFX/battle.wav runs 1:35", err);
        Assert.Contains("Tracks", err);
    }

    [Fact]
    public void Scan_stays_silent_for_short_sfx_and_for_long_tracks()
    {
        Directory.CreateDirectory(Path2("SFX"));
        Directory.CreateDirectory(Path2("Tracks"));
        TestWav.WriteSine(Path2("SFX", "hit.wav"), seconds: 0.1);
        WriteLongWav("Tracks/overworld.wav", seconds: 95);

        var (code, _, err) = Run("scan", _dir);

        Assert.Equal(0, code);
        Assert.Equal("", err);
    }

    [Fact]
    public void The_threshold_is_a_single_named_constant()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), AudioDuration.SfxDurationWarningThreshold);
    }

    [Fact]
    public void Warnings_leave_the_manifest_and_cue_sets_unchanged()
    {
        Directory.CreateDirectory(Path2("SFX"));
        Directory.CreateDirectory(Path2("Tracks"));
        WriteLongWav("SFX/battle.wav", seconds: 95);
        TestWav.WriteSine(Path2("SFX", "hit.wav"), seconds: 0.1);
        File.WriteAllBytes(Path2("Tracks", "overworld.ogg"), Array.Empty<byte>());

        var (code, _, err) = Run("scan", _dir);

        Assert.Equal(0, code);
        Assert.Contains("warning: SFX/battle.wav", err); // the warning fired...

        var manifest = AudioLibraryManifestJson.Deserialize(File.ReadAllText(Path2("audio-manifest.json")));
        Assert.Equal(new[] { "battle", "hit" }, manifest.Sfx);   // ...and classification did not move
        Assert.Equal(new[] { "overworld" }, manifest.Tracks);
    }

    [Fact]
    public void Malformed_sfx_files_stay_warnless_rather_than_failing()
    {
        Directory.CreateDirectory(Path2("SFX"));
        File.WriteAllBytes(Path2("SFX", "garbage.wav"), Array.Empty<byte>());

        var (code, _, err) = Run("scan", _dir);

        Assert.Equal(0, code);
        Assert.DoesNotContain("runs", err); // an unwalkable header warns about nothing; scan still succeeds
    }
}
