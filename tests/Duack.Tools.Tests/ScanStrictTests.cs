namespace DuackCli.Tests;

/// <summary>
/// The strict CI gate and machine-readable report (#207): <c>scan --strict</c> exits non-zero when
/// the ScanReport carries findings (an ambiguous cue or a long-SFX misfile), so a CI step fails
/// loudly; <c>scan --report</c> writes the report's snake_case JSON for CI annotation. Warnings
/// alone (non-strict) keep exiting 0 - the report never classifies and never fails on its own
/// (C1, C9).
/// </summary>
public class ScanStrictTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "duack-scan-strict-" + Guid.NewGuid().ToString("N"));

    public ScanStrictTests() => Directory.CreateDirectory(_dir);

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

    private string Wav(params string[] path)
    {
        var full = Path.Combine(new[] { _dir }.Concat(path).ToArray());
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        TestWav.WriteSine(full, seconds: 0.1);
        return full;
    }

    private string LongSfxWav(string name)
    {
        var full = Path.Combine(_dir, "SFX", name);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        TestWav.WriteSine(full, seconds: (AudioDuration.SfxDurationWarningThreshold + TimeSpan.FromSeconds(1)).TotalSeconds);
        return full;
    }

    [Fact]
    public void Strict_scan_exits_zero_on_a_clean_root()
    {
        Wav("SFX", "laser.wav");
        Wav("Tracks", "theme.wav");

        var (code, _, _) = Run("scan", _dir, "--strict");

        Assert.Equal(0, code);
    }

    [Fact]
    public void Strict_scan_exits_one_on_an_ambiguous_cue()
    {
        Wav("SFX", "battle.wav");
        Wav("Tracks", "battle.wav");

        var (code, outText, errText) = Run("scan", _dir, "--strict");

        Assert.Equal(1, code);
        Assert.Contains("battle", errText);
        Assert.Contains("manifest", outText); // the manifest still lands: findings fail the gate, not the scan
    }

    [Fact]
    public void Strict_scan_exits_one_on_a_long_sfx()
    {
        Wav("SFX", "laser.wav");
        LongSfxWav("cutscene.wav");

        var (code, _, errText) = Run("scan", _dir, "--strict");

        Assert.Equal(1, code);
        Assert.Contains("cutscene.wav", errText);
    }

    [Fact]
    public void A_plain_scan_still_exits_zero_on_findings()
    {
        Wav("SFX", "battle.wav");
        Wav("Tracks", "battle.wav");
        LongSfxWav("cutscene.wav");

        var (code, _, _) = Run("scan", _dir);

        Assert.Equal(0, code); // warnings warn (C1); only --strict turns findings into a failure
    }

    [Fact]
    public void Report_writes_the_machine_readable_json()
    {
        Wav("SFX", "laser.wav");
        LongSfxWav("cutscene.wav");
        var reportPath = Path.Combine(_dir, "scan-report.json");

        var (code, _, _) = Run("scan", _dir, "--report", reportPath);

        Assert.Equal(0, code);
        var json = File.ReadAllText(reportPath);
        Assert.Contains("\"long_sfx_warnings\"", json);
        Assert.Contains("cutscene.wav", json);
        Assert.Contains("\"ambiguity_count\": 0", json);
        Assert.Contains("\"strict_failure\": true", json);
        Assert.Contains("\"cue\": \"laser\"", json);
    }

    [Fact]
    public void Strict_and_report_combine_for_a_ci_step()
    {
        Wav("SFX", "laser.wav");
        var reportPath = Path.Combine(_dir, "scan-report.json");

        var (code, _, _) = Run("scan", _dir, "--strict", "--report", reportPath);

        Assert.Equal(0, code);
        var json = File.ReadAllText(reportPath);
        Assert.Contains("\"strict_failure\": false", json);
    }
}
