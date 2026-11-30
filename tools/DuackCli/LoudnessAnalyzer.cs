using Duack;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NAudio.Wave;

namespace DuackCli;

/// <summary>Loudness of one measured track: linear RMS and peak plus name and path; the Db properties convert to decibels (-Infinity floor when the linear value is zero).</summary>
public sealed record TrackLoudness(string Name, string Path, double Rms, double Peak)
{
    /// <summary>RMS in decibels (20·log10); -Infinity when the linear RMS is zero.</summary>
    public double RmsDb => Rms > 0 ? 20.0 * Math.Log10(Rms) : double.NegativeInfinity;
    /// <summary>Peak in decibels (20·log10); -Infinity when the linear peak is zero.</summary>
    public double PeakDb => Peak > 0 ? 20.0 * Math.Log10(Peak) : double.NegativeInfinity;
}

/// <summary>Loudness measurement with the same shape as <see cref="TrackLoudness"/>; converts implicitly either way, so call sites can use either name.</summary>
public sealed record LoudnessMeasurement(string Name, string Path, double Rms, double Peak)
{
    /// <summary>RMS in decibels (20·log10); -Infinity when the linear RMS is zero.</summary>
    public double RmsDb => Rms > 0 ? 20.0 * Math.Log10(Rms) : double.NegativeInfinity;
    /// <summary>Peak in decibels (20·log10); -Infinity when the linear peak is zero.</summary>
    public double PeakDb => Peak > 0 ? 20.0 * Math.Log10(Peak) : double.NegativeInfinity;
    /// <summary>Converts the measurement to the <see cref="TrackLoudness"/> shape.</summary>
    public static implicit operator TrackLoudness(LoudnessMeasurement m) => new(m.Name, m.Path, m.Rms, m.Peak);
    /// <summary>Converts a <see cref="TrackLoudness"/> to a measurement.</summary>
    public static implicit operator LoudnessMeasurement(TrackLoudness t) => new(t.Name, t.Path, t.Rms, t.Peak);
}

/// <summary>The loudness operations behind the CLI's normalize command: RMS/peak measurement of WAV files, gain to match a reference, and gain-applied writes.</summary>
public static class LoudnessAnalyzer
{
    /// <summary>Measures one WAV file end to end and returns its RMS and peak (linear) with the file's name and path. Throws when the path is missing or the file does not exist.</summary>
    public static TrackLoudness Measure(string wavPath)
    {
        if (string.IsNullOrWhiteSpace(wavPath))
            throw new ArgumentException("wav path is required.", nameof(wavPath));
        if (!File.Exists(wavPath))
            throw new FileNotFoundException("wav file not found.", wavPath);

        double sumSquares = 0;
        double peak = 0;
        long count = 0;

        using (var reader = new WaveFileReader(wavPath))
        {
            var provider = reader.ToSampleProvider();
            var buffer = new float[8192];
            int read;
            while ((read = provider.Read(buffer, 0, buffer.Length)) > 0)
            {
                for (var i = 0; i < read; i++)
                {
                    var s = buffer[i];
                    var a = Math.Abs(s);
                    if (a > peak) peak = a;
                    sumSquares += (double)s * s;
                    count++;
                }
            }
        }

        var rms = count > 0 ? Math.Sqrt(sumSquares / count) : 0.0;
        return new TrackLoudness(Path.GetFileNameWithoutExtension(wavPath), wavPath, rms, peak);
    }

    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness Analyze(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness MeasureTrack(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness GetLoudness(string wavPath) => Measure(wavPath);

    /// <summary>Measures every path, preserving order. Throws when the sequence is null.</summary>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> wavPaths)
    {
        if (wavPaths is null) throw new ArgumentNullException(nameof(wavPaths));
        return wavPaths.Select(Measure).ToList();
    }

    /// <inheritdoc cref="MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> wavPaths) => MeasureAll(wavPaths);
    /// <inheritdoc cref="MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> wavPaths) => MeasureAll(wavPaths);

    /// <summary>The track with the highest RMS, or null when the sequence is empty. Ties go to the first.</summary>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> tracks)
    {
        if (tracks is null) throw new ArgumentNullException(nameof(tracks));
        return tracks.OrderByDescending(t => t.Rms).FirstOrDefault();
    }

    /// <inheritdoc cref="Loudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> tracks) => Loudest(tracks);
    /// <inheritdoc cref="Loudest"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> tracks) => Loudest(tracks);

    /// <summary>Linear gain that brings <paramref name="track"/>'s RMS up to <paramref name="reference"/>'s (1.0 when either RMS is zero, so silence never divides by zero).</summary>
    public static double GainToMatch(TrackLoudness track, TrackLoudness reference)
    {
        if (track is null) throw new ArgumentNullException(nameof(track));
        if (reference is null) throw new ArgumentNullException(nameof(reference));
        if (track.Rms <= 0 || reference.Rms <= 0) return 1.0;
        return reference.Rms / track.Rms;
    }

    /// <summary><see cref="GainToMatch"/> in decibels (20·log10 of the linear gain; 0 dB when the gain is not positive).</summary>
    public static double GainDbToMatch(TrackLoudness track, TrackLoudness reference)
    {
        var gain = GainToMatch(track, reference);
        return gain > 0 ? 20.0 * Math.Log10(gain) : 0.0;
    }

    /// <inheritdoc cref="GainToMatch"/>
    public static double Gain(TrackLoudness track, TrackLoudness reference) => GainToMatch(track, reference);
    /// <inheritdoc cref="GainDbToMatch"/>
    public static double GainDb(TrackLoudness track, TrackLoudness reference) => GainDbToMatch(track, reference);

    /// <inheritdoc cref="NormalizeFile"/>
    public static void Normalize(string inputPath, string outputPath, double gain) => NormalizeFile(inputPath, outputPath, gain);
    /// <summary>Writes <paramref name="inputPath"/> to <paramref name="outputPath"/> with <paramref name="gain"/> applied, clamping samples to [-1, 1] (hard-limited, not normalized again). Creates the output directory; throws when the input is missing or unreadable.</summary>
    public static void NormalizeFile(string inputPath, string outputPath, double gain)
    {
        if (string.IsNullOrWhiteSpace(inputPath)) throw new ArgumentException("input path is required.", nameof(inputPath));
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("output path is required.", nameof(outputPath));
        if (!File.Exists(inputPath)) throw new FileNotFoundException("wav file not found.", inputPath);

        using var reader = new WaveFileReader(inputPath);
        var format = reader.WaveFormat;
        var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        using var writer = new WaveFileWriter(outputPath, format);
        var provider = reader.ToSampleProvider();
        var buffer = new float[8192];
        int read;
        while ((read = provider.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                var v = buffer[i] * (float)gain;
                if (v > 1f) v = 1f;
                else if (v < -1f) v = -1f;
                buffer[i] = v;
            }
            writer.WriteSamples(buffer, 0, read);
        }
    }

    /// <inheritdoc cref="NormalizeFile"/>
    public static void WriteNormalized(string inputPath, string outputPath, double gain) => NormalizeFile(inputPath, outputPath, gain);
    /// <inheritdoc cref="NormalizeFile"/>
    public static void ApplyGain(string inputPath, string outputPath, double gain) => NormalizeFile(inputPath, outputPath, gain);

    /// <summary>Measures every WAV in <paramref name="inputDir"/>, then writes each to <paramref name="outputDir"/> with the gain that matches the loudest track's RMS (the loudest itself passes through at 1.0). Returns each track with the gain applied; an empty input dir returns an empty list.</summary>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string inputDir, string outputDir)
    {
        if (string.IsNullOrWhiteSpace(inputDir)) throw new ArgumentException("input dir is required.", nameof(inputDir));
        if (string.IsNullOrWhiteSpace(outputDir)) throw new ArgumentException("output dir is required.", nameof(outputDir));
        if (!Directory.Exists(inputDir)) throw new DirectoryNotFoundException($"directory not found: {inputDir}");

        var wavPaths = Directory.EnumerateFiles(inputDir, "*.wav")
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var measurements = wavPaths.Select(Measure).ToList();
        var reference = Loudest(measurements);
        var results = new List<(TrackLoudness, double)>();

        Directory.CreateDirectory(outputDir);
        foreach (var m in measurements)
        {
            var gain = reference is null ? 1.0 : GainToMatch(m, reference);
            var outPath = Path.Combine(outputDir, Path.GetFileName(m.Path));
            NormalizeFile(m.Path, outPath, gain);
            results.Add((m, gain));
        }

        return results;
    }

    /// <inheritdoc cref="NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string inputDir, string outputDir) => NormalizeDirectory(inputDir, outputDir);
    /// <inheritdoc cref="NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string inputDir, string outputDir) => NormalizeDirectory(inputDir, outputDir);

    // Extra aliases for discoverability.
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness MeasureRms(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness Rms(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness Compute(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness ComputeLoudness(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness GetRms(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness AnalyzeFile(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="Measure"/>
    public static TrackLoudness MeasureFile(string wavPath) => Measure(wavPath);
    /// <inheritdoc cref="NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeTracks(string inputDir, string outputDir) => NormalizeDirectory(inputDir, outputDir);
    /// <inheritdoc cref="NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeWavs(string inputDir, string outputDir) => NormalizeDirectory(inputDir, outputDir);
}


