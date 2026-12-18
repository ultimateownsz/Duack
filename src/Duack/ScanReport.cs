using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Duack;

/// <summary>
/// One cue's scan finding: the resolved role, what decided it (the provenance C9 asks the report to
/// carry), and the physical file. Read-only data - the precedence chain decided the role before the
/// report existed (C1: the report surfaces, it never classifies).
/// </summary>
public sealed record ScanReportCue(string Cue, AudioRole Role, ClassificationSource ClassifiedBy, string Path);

/// <summary>
/// Scan findings as data (#207, C9): per-cue resolved role and deciding source, classification
/// warnings, long-SFX findings, and an ambiguity count - built by <see cref="FromDirectory"/> from
/// the same role resolution the loader uses, so a code-only consumer (build script, game-side
/// check) reads findings and decides what they mean with no CLI dependency. The report never
/// classifies (C1) and never fails: reserved values, unknown values, and both-role cues warn; the
/// consumer decides severity, optionally through <see cref="StrictFailure"/>.
/// </summary>
public sealed class ScanReport
{
    private ScanReport(AudioLibrary library, IReadOnlyList<ScanReportCue> cues, IReadOnlyList<string> warnings, IReadOnlyList<string> longSfxWarnings, int ambiguityCount)
    {
        Library = library;
        Cues = cues;
        Warnings = warnings;
        LongSfxWarnings = longSfxWarnings;
        AmbiguityCount = ambiguityCount;
    }

    /// <summary>The scanned library the report's cues were resolved from: one scan answers the manifest and the report.</summary>
    public AudioLibrary Library { get; }

    /// <summary>Every cue's resolved role, deciding source, and physical path.</summary>
    public IReadOnlyList<ScanReportCue> Cues { get; }

    /// <summary>Classification warnings: reserved or unknown role values, cues resolving to both roles.</summary>
    public IReadOnlyList<string> Warnings { get; }

    /// <summary>Audio in <c>SFX/</c> running at least the warning threshold - almost always a misfiled music track.</summary>
    public IReadOnlyList<string> LongSfxWarnings { get; }

    /// <summary>How many cues resolve to both roles (the first file wins; the count is the strict gate's core input).</summary>
    public int AmbiguityCount { get; }

    /// <summary>True when a strict consumer should fail the build: an ambiguous cue or a long-SFX finding.</summary>
    public bool StrictFailure => AmbiguityCount > 0 || LongSfxWarnings.Count > 0;

    /// <summary>
    /// Scans <paramref name="audioRoot"/> and builds the report from the same role resolution the loader
    /// uses: <see cref="AudioLibrary.ScanDirectory(string, ICollection{string}?, ICollection{string}?)"/> for
    /// cues, warnings, and ambiguity, plus the long-SFX duration findings (header arithmetic, no decode -
    /// a warning that never reclassifies, C1).
    /// </summary>
    public static ScanReport FromDirectory(string audioRoot)
    {
        if (audioRoot is null) throw new ArgumentNullException(nameof(audioRoot));

        var warnings = new List<string>();
        var ambiguousCues = new List<string>();
        var library = AudioLibrary.ScanDirectory(audioRoot, warnings, ambiguousCues);

        var cues = new List<ScanReportCue>(library.Entries.Count);
        foreach (var entry in library.Entries)
            cues.Add(new ScanReportCue(entry.Cue, entry.Role, entry.ClassifiedBy, entry.Path));

        var longSfx = new List<string>();
        var sfxDirectory = Path.Combine(audioRoot, AudioLibrary.SfxDirectoryName);
        if (Directory.Exists(sfxDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(sfxDirectory))
            {
                if (!AudioDuration.TryRead(file, out var duration))
                    continue;
                if (duration < AudioDuration.SfxDurationWarningThreshold)
                    continue;
                longSfx.Add(
                    $"{AudioLibrary.SfxDirectoryName}/{Path.GetFileName(file)} runs {(int)duration.TotalMinutes}:{duration.Seconds:D2} " +
                    $"- music usually lives in {AudioLibrary.TracksDirectoryName}/");
            }
        }

        return new ScanReport(library, cues, warnings, longSfx, ambiguousCues.Count);
    }
}

/// <summary>
/// Wire format for the scan report (#207): snake_case JSON a CI system annotates the offending
/// files from, mirroring <see cref="AudioLibraryManifestJson"/>'s source-generated public face.
/// Malformed input throws <see cref="JsonException"/> at the trust boundary.
/// </summary>
public static class ScanReportJson
{
    /// <summary>Serializes a report to its snake_case wire form (indented; one line per finding).</summary>
    public static string Serialize(ScanReport report) =>
        JsonSerializer.Serialize(report, ScanReportJsonContext.Default.ScanReport);
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    WriteIndented = true)]
[JsonSerializable(typeof(ScanReport))]
internal partial class ScanReportJsonContext : JsonSerializerContext;
