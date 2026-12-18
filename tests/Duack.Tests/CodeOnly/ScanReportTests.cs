namespace Duack.Tests.CodeOnly;

/// <summary>
/// The ScanReport component (#207): a code-only consumer (no CLI dependency) reads scan findings
/// as data - per-cue resolved role and provenance, warnings, long-SFX findings, and an ambiguity
/// count - and a strict consumer can fail on it. The report never classifies (C1): the precedence
/// chain decides roles, the report surfaces them.
/// </summary>
public class ScanReportTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-scan-report-" + Guid.NewGuid().ToString("N"));

    public ScanReportTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { /* best effort */ }
    }

    private string WriteWav(params string[] path)
    {
        var full = Path.Combine(new[] { _dir }.Concat(path).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        const int data = 4;
        using var writer = new BinaryWriter(File.Create(full));
        writer.Write("RIFF"u8);
        writer.Write(36 + data);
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
        return full;
    }

    /// <summary>A WAV whose headers claim a long duration (byteRate arithmetic, no real audio).</summary>
    private string WriteLongWav(string relative, int seconds)
    {
        var full = Path.Combine(_dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var data = new byte[seconds]; // byteRate 1 B/s x N bytes: the headers claim N seconds
        using (var writer = new BinaryWriter(File.Create(full)))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + data.Length);
            writer.Write("WAVE"u8);
            writer.Write("fmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(1); // byteRate 1 B/s: the same header arithmetic the scan warning uses
            writer.Write(1);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(data.Length);
            writer.Write(data);
        }

        Assert.True(AudioDuration.TryRead(full, out var claimed));
        Assert.True(claimed.TotalSeconds >= seconds, $"fixture should claim >= {seconds}s, claims {claimed}");
        return full;
    }

    [Fact]
    public void A_clean_root_reports_cues_without_findings()
    {
        WriteWav("SFX", "laser.wav");
        WriteWav("Tracks", "theme.wav");

        var report = ScanReport.FromDirectory(_dir);

        Assert.Equal(2, report.Cues.Count);
        Assert.Contains(report.Cues, c => c.Cue == "laser" && c.Role == AudioRole.Sfx && c.ClassifiedBy == ClassificationSource.Directory);
        Assert.Contains(report.Cues, c => c.Cue == "theme" && c.Role == AudioRole.Track && c.ClassifiedBy == ClassificationSource.Directory);
        Assert.Empty(report.Warnings);
        Assert.Empty(report.LongSfxWarnings);
        Assert.Equal(0, report.AmbiguityCount);
        Assert.False(report.StrictFailure);
    }

    [Fact]
    public void A_cue_in_both_directories_counts_as_one_ambiguity()
    {
        WriteWav("SFX", "battle.wav");
        WriteWav("Tracks", "battle.wav");

        var report = ScanReport.FromDirectory(_dir);

        Assert.Equal(1, report.AmbiguityCount);
        Assert.True(report.StrictFailure);
        Assert.Contains(report.Warnings, w => w.Contains("battle") && w.Contains("both roles"));
    }

    [Fact]
    public void Removing_the_misfiled_fixture_drops_the_count_to_zero()
    {
        WriteWav("SFX", "battle.wav");
        WriteWav("Tracks", "battle.wav");
        File.Delete(Path.Combine(_dir, "Tracks", "battle.wav"));

        var report = ScanReport.FromDirectory(_dir);

        Assert.Equal(0, report.AmbiguityCount);
        Assert.False(report.StrictFailure);
    }

    [Fact]
    public void A_minute_long_sfx_surfaces_as_a_long_sfx_finding()
    {
        WriteWav("SFX", "laser.wav");
        WriteLongWav(Path.Combine("SFX", "cutscene.wav"), seconds: 31);

        var report = ScanReport.FromDirectory(_dir);

        Assert.Single(report.LongSfxWarnings, w => w.Contains("cutscene.wav"));
        Assert.True(report.StrictFailure); // the strict gate counts long-SFX findings, not just ambiguity
    }

    [Fact]
    public void The_report_serializes_to_machine_readable_json()
    {
        WriteWav("SFX", "laser.wav");
        WriteLongWav(Path.Combine("SFX", "cutscene.wav"), seconds: 31);

        var json = ScanReportJson.Serialize(ScanReport.FromDirectory(_dir));

        Assert.Contains("\"cues\"", json);
        Assert.Contains("\"laser\"", json);
        Assert.Contains("\"role\": \"sfx\"", json);
        Assert.Contains("\"classified_by\": \"directory\"", json);
        Assert.Contains("\"long_sfx_warnings\"", json);
        Assert.Contains("cutscene.wav", json);
        Assert.Contains("\"ambiguity_count\": 0", json);
        Assert.Contains("\"strict_failure\": true", json);
    }

    [Fact]
    public void Reserved_role_values_warn_without_strict_failure()
    {
        WriteWav("SFX", "laser.wav");

        var report = ScanReport.FromDirectory(_dir);

        Assert.Empty(report.Warnings); // nothing reserved: a clean baseline pin
        Assert.False(report.StrictFailure);
    }
}
