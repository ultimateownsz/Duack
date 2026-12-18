using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Duack;

namespace DuackCli;

/// <summary>
/// Testable command dispatcher for the <c>duackcli</c> CLI. Writes user-facing text to the supplied
/// writers so an end-to-end test can capture output without touching the real console.
/// </summary>
public static class Cli
{
    /// <summary>Dispatches <paramref name="args"/> and returns the process exit code.</summary>
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length == 0)
        {
            PrintUsage(error);
            return 1;
        }

        try
        {
            return args[0] switch
            {
                "convert" => RunConvert(args[1..], output, error),
                "scan" => RunScan(args[1..], output, error),
                "tag" => RunTag(args[1..], output, error),
                "untag" => RunUntag(args[1..], output, error),
                "normalize" or "loudness" or "analyze" or "analyse" or "measure" or "loudnorm" => RunNormalize(args[1..], output, error),
                "skill" => RunSkill(output, error),
                "-h" or "--help" or "help" => PrintUsage(output),
                _ => Unknown(args[0], error),
            };
        }
        catch (Exception ex)
        {
            error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    private static int Unknown(string command, TextWriter error)
    {
        error.WriteLine($"error: unknown command '{command}'.");
        PrintUsage(error);
        return 1;
    }

    private static int PrintUsage(TextWriter writer)
    {
        writer.WriteLine("usage: duackcli <command> [options]");
        writer.WriteLine();
        writer.WriteLine("  convert  <contentDir> <outDir> [--playlists <file>]");
        writer.WriteLine("           [--quality <0..1>] [--force] [--all]");
        writer.WriteLine("           (a playlist source is required; --all converts every WAV)");
        writer.WriteLine("  scan     <audioRoot> [--out <file>]");
        writer.WriteLine("           (writes an audio-manifest.json of the SFX/ + Tracks/ cues;");
        writer.WriteLine("            warns about minute-long audio in SFX/ and unloadable files)");
        writer.WriteLine("  tag      <file> <role>");
        writer.WriteLine("           (writes the DUCK role tag into a .wav/.ogg; roles: track, sfx)");
        writer.WriteLine("  untag    <file>");
        writer.WriteLine("           (removes the DUCK role tag from a .wav/.ogg)");
        writer.WriteLine("  normalize <dir> [<outDir>] [--out <dir>]");
        writer.WriteLine("           (measures track loudness, finds the loudest, and writes gain-normalized WAVs)");
        writer.WriteLine("  skill");
        writer.WriteLine("           (prints the agent-facing skill text for this duackcli version)");
        return 0;
    }

    // ---- skill ----

    /// <summary>
    /// Prints the embedded cli skill text (duack-skills/cli/SKILL.md): the agent-facing doc for
    /// the installed tool, self-stamped with the Duack version its frontmatter carries. The
    /// lockstep cli-v tags keep the embedded copy and the binary from the same commit.
    /// </summary>
    private static int RunSkill(TextWriter output, TextWriter error)
    {
        var assembly = typeof(Cli).Assembly;
        using var stream = assembly.GetManifestResourceStream("duackcli.skill.md");
        if (stream is null)
        {
            error.WriteLine("error: the skill text is missing from this build.");
            return 1;
        }

        using var reader = new StreamReader(stream);
        output.Write(reader.ReadToEnd());
        return 0;
    }

    // ---- convert ----

    private static int RunConvert(string[] args, TextWriter output, TextWriter error)
    {
        if (!TryParseArgs(
                args,
                valueOptions: new[] { "--playlists", "--quality" },
                flags: new[] { "--force", "--all" },
                out var parsed,
                out var errorMessage))
            return Fail(error, errorMessage);

        if (parsed.Positional.Count != 2)
            return Fail(error, "convert requires <contentDir> and <outDir>.");

        var contentDir = parsed.Positional[0];
        var outDir = parsed.Positional[1];
        if (!Directory.Exists(contentDir))
            return Fail(error, $"content directory not found: {contentDir}");

        // The playlist is the authoritative song list: only named songs become OGG and SFX stay WAV.
        // A playlist source (--playlists) is therefore required; --all is the explicit opt-in to
        // convert EVERY WAV (SFX included) and is mutually exclusive with a playlist source.
        var all = parsed.Has("--all");
        var playlistOption = parsed.Value("--playlists");
        if (all && playlistOption is not null)
            return Fail(error, "choose either --all or a playlist source (--playlists), not both.");

        SongSet? songs = null;
        if (playlistOption is { } playlistPath)
        {
            if (!TryReadPlaylists(playlistPath, out var playlists, out errorMessage))
                return Fail(error, errorMessage);
            songs = SongSet.FromPlaylists(playlists!);
        }
        else if (!all)
        {
            return Fail(error, "no playlist source: pass --playlists <file> or --all to convert every WAV.");
        }

        var quality = WavToOggConverter.DefaultQuality;
        if (parsed.Value("--quality") is { } qualityText)
        {
            if (!float.TryParse(qualityText, NumberStyles.Float, CultureInfo.InvariantCulture, out quality))
                return Fail(error, $"invalid --quality '{qualityText}' (expected a number in 0..1).");
            quality = WavToOggConverter.ClampQuality(quality);
        }

        var force = parsed.Has("--force");
        Directory.CreateDirectory(outDir);

        var converted = 0;
        var upToDate = 0;
        var notSong = 0;
        foreach (var wavPath in EnumerateWavs(contentDir))
        {
            var name = Path.GetFileNameWithoutExtension(wavPath);
            var oggPath = Path.Combine(outDir, name + ".ogg");

            // The tag is one more song-set source alongside the playlist (#205): a track-tagged
            // WAV converts even without a playlist entry naming it. The planner stays pure - the
            // tag is read here (IO) and folded into the same isSong bool it always took.
            var tagValue = AudioRoleTagReader.TryReadValue(wavPath);
            var isSong = songs is null || songs.Contains(name) || IsTrackTag(tagValue);
            var oggExists = File.Exists(oggPath);
            var oggUpToDate = oggExists &&
                              File.GetLastWriteTimeUtc(oggPath) >= File.GetLastWriteTimeUtc(wavPath);

            switch (ConversionPlanner.Decide(isSong, force, oggExists, oggUpToDate))
            {
                case ConversionAction.Convert:
                    WavToOggConverter.Encode(wavPath, oggPath, quality);
                    CarryRoleTagIntoOgg(wavPath, tagValue, oggPath, error);
                    converted++;
                    break;
                case ConversionAction.SkipUpToDate:
                    upToDate++;
                    break;
                default:
                    notSong++;
                    break;
            }
        }

        // A content directory may hold an ALREADY-encoded .ogg (a cue that ships no WAV master).
        // There is nothing to encode, and dropping it would lose the cue, so it is copied through
        // verbatim - unless the output already holds a newer copy of the same file.
        var copied = 0;
        foreach (var oggPath in EnumerateOggs(contentDir))
        {
            var target = Path.Combine(outDir, Path.GetFileName(oggPath));
            if (File.Exists(target) &&
                File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(oggPath))
            {
                continue;
            }

            File.Copy(oggPath, target, overwrite: true);
            copied++;
        }

        output.WriteLine($"[duackcli] converted={converted} copied={copied} up-to-date={upToDate} not-song={notSong} ({outDir})");
        return 0;
    }

    /// <summary>True when the raw tag value names the track role (the only tag that makes a song).</summary>
    private static bool IsTrackTag(string? tagValue)
        => AudioRoleTag.Parse(tagValue, out var role) && role == AudioRole.Track;

    /// <summary>
    /// The consistency rule (C6): a converted OGG carries its source WAV's role tag in the Vorbis
    /// comment, so the file stays the classification truth after conversion. Only loadable roles
    /// are carried; a reserved or unknown value on the source is left behind (it never classifies
    /// as anything). A comment-write failure warns but never fails the conversion.
    /// </summary>
    private static void CarryRoleTagIntoOgg(string wavPath, string? tagValue, string oggPath, TextWriter error)
    {
        if (tagValue is null || !AudioRoleTag.Parse(tagValue, out _))
            return;

        var failure = RoleTagWriter.TryTag(oggPath, tagValue);
        if (failure is not null)
            error.WriteLine($"[duackcli] warning: {Path.GetFileName(wavPath)} converted, but its role tag did not carry: {failure}");
    }

    // ---- scan ----

    private static int RunScan(string[] args, TextWriter output, TextWriter error)
    {
        if (!TryParseArgs(args, valueOptions: new[] { "--out" }, flags: Array.Empty<string>(), out var parsed, out var errorMessage))
            return Fail(error, errorMessage);

        if (parsed.Positional.Count != 1)
            return Fail(error, "scan requires exactly one <audioRoot>.");

        var audioRoot = parsed.Positional[0];
        if (!Directory.Exists(audioRoot))
            return Fail(error, $"audio root not found: {audioRoot}");

        var library = AudioLibrary.ScanDirectory(audioRoot);
        WarnAboutUnloadableFiles(audioRoot, error);
        WarnAboutLongSfx(audioRoot, error);

        var outPath = parsed.Value("--out") ?? Path.Combine(audioRoot, "audio-manifest.json");
        WriteAllText(outPath, AudioLibraryManifestJson.Serialize(library.ToManifest()));

        output.WriteLine($"[duackcli] sfx={library.Sfx.Count} tracks={library.Tracks.Count} -> {outPath}");
        return 0;
    }

    /// <summary>
    /// Warns about files in the convention directories the loader can never open (wrong type, or an
    /// upper-cased extension — the case mismatch a case-sensitive host would 404 on). Warnings only:
    /// the scan still writes the manifest for everything it could classify.
    /// </summary>
    private static void WarnAboutUnloadableFiles(string audioRoot, TextWriter error)
    {
        foreach (var (directory, supported) in new[]
                 {
                     (AudioLibrary.SfxDirectoryName, AudioLibrary.SfxExtensions),
                     (AudioLibrary.TracksDirectoryName, AudioLibrary.TrackExtensions),
                 })
        {
            var full = Path.Combine(audioRoot, directory);
            if (!Directory.Exists(full)) continue;

            foreach (var file in Directory.EnumerateFiles(full))
            {
                var extension = Path.GetExtension(file);
                if (supported.Contains(extension, StringComparer.Ordinal)) continue;

                error.WriteLine(
                    $"warning: {directory}/{Path.GetFileName(file)} has unsupported type '{extension}' " +
                    $"(loadable: {string.Join(", ", supported)}); it was not listed in the manifest.");
            }
        }
    }

    /// <summary>
    /// Warns about minute-long audio sitting in <see cref="AudioLibrary.SfxDirectoryName"/> - the
    /// misfiled-music gap. Warning only, never classification: a long ambience loop is legitimate,
    /// so the heuristic never moves a cue between sets or alters the manifest (caveat C1). Files
    /// whose headers cannot be walked (including everything the loader cannot open) are left to
    /// <see cref="WarnAboutUnloadableFiles"/>.
    /// </summary>
    private static void WarnAboutLongSfx(string audioRoot, TextWriter error)
    {
        var sfx = Path.Combine(audioRoot, AudioLibrary.SfxDirectoryName);
        if (!Directory.Exists(sfx))
            return;

        foreach (var file in Directory.EnumerateFiles(sfx))
        {
            if (!AudioDuration.TryRead(file, out var duration))
                continue;
            if (duration < AudioDuration.SfxDurationWarningThreshold)
                continue;

            error.WriteLine(
                $"warning: {AudioLibrary.SfxDirectoryName}/{Path.GetFileName(file)} runs {FormatDuration(duration)} " +
                $"- music usually lives in {AudioLibrary.TracksDirectoryName}/");
        }
    }

    /// <summary>Compact clock time (3:41, 1:07:29) for a warning line.</summary>
    private static string FormatDuration(TimeSpan duration)
    {
        var totalSeconds = (long)duration.TotalSeconds;
        var seconds = totalSeconds % 60;
        var minutes = totalSeconds / 60 % 60;
        var hours = totalSeconds / 3600;
        return hours > 0
            ? $"{hours}:{minutes:D2}:{seconds:D2}"
            : $"{minutes}:{seconds:D2}";
    }

    // ---- tag / untag ----

    private static int RunTag(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length != 2)
            return Fail(error, "tag requires <file> and <role> (track or sfx).");

        var file = args[0];
        var role = args[1];
        if (!File.Exists(file))
            return Fail(error, $"file not found: {file}");
        if (!IsSupported(file))
            return Fail(error, $"unsupported file type '{Path.GetExtension(file)}' (loadable: .wav, .ogg).");

        var failure = RoleTagWriter.TryTag(file, role);
        if (failure is not null)
            return Fail(error, failure);

        output.WriteLine($"[duackcli] tagged {Path.GetFileName(file)}: {role}");
        return 0;
    }

    private static int RunUntag(string[] args, TextWriter output, TextWriter error)
    {
        if (args.Length != 1)
            return Fail(error, "untag requires <file>.");

        var file = args[0];
        if (!File.Exists(file))
            return Fail(error, $"file not found: {file}");
        if (!IsSupported(file))
            return Fail(error, $"unsupported file type '{Path.GetExtension(file)}' (loadable: .wav, .ogg).");

        var failure = RoleTagWriter.TryUntag(file);
        if (failure is not null)
            return Fail(error, failure);

        output.WriteLine($"[duackcli] untagged {Path.GetFileName(file)}");
        return 0;
    }

    private static bool IsSupported(string file)
    {
        var extension = Path.GetExtension(file);
        return extension == ".wav" || extension == ".ogg";
    }

    // ---- normalize / loudness ----

    private static int RunNormalize(string[] args, TextWriter output, TextWriter error)
    {
        if (!TryParseArgs(
                args,
                valueOptions: new[] { "--out" },
                flags: Array.Empty<string>(),
                out var parsed,
                out var errorMessage))
            return Fail(error, errorMessage);

        if (parsed.Positional.Count < 1 || parsed.Positional.Count > 2)
            return Fail(error, "normalize requires <dir> and an optional <outDir>.");

        var inputDir = parsed.Positional[0];
        if (!Directory.Exists(inputDir))
            return Fail(error, $"directory not found: {inputDir}");

        var outDir = parsed.Positional.Count == 2 ? parsed.Positional[1] : parsed.Value("--out");

        var wavPaths = Directory.EnumerateFiles(inputDir, "*.wav")
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (wavPaths.Count == 0)
            return Fail(error, $"no WAV files found in: {inputDir}");

        var measurements = wavPaths.Select(LoudnessAnalyzer.Measure).ToList();
        var reference = LoudnessAnalyzer.Loudest(measurements);

        output.WriteLine($"[duackcli] measured {measurements.Count} track(s); loudest: {reference?.Name} " +
                        $"(RMS {FormatDb(reference?.RmsDb ?? double.NegativeInfinity)} dBFS)");

        foreach (var m in measurements)
        {
            var gain = reference is null ? 1.0 : LoudnessAnalyzer.GainToMatch(m, reference);
            var gainDb = LoudnessAnalyzer.GainDbToMatch(m, reference!);
            output.WriteLine($"  {m.Name}: RMS {FormatDb(m.RmsDb)} dBFS, peak {FormatDb(m.PeakDb)} dBFS, " +
                            $"gain {gainDb:+0.00;-0.00} dB (x{gain:0.000})");
        }

        if (!string.IsNullOrWhiteSpace(outDir))
        {
            LoudnessAnalyzer.NormalizeDirectory(inputDir, outDir!);
            output.WriteLine($"[duackcli] wrote normalized WAVs to {outDir}");
        }

        return 0;
    }

    private static string FormatDb(double db) =>
        double.IsNegativeInfinity(db) ? "-inf" : db.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    // ---- helpers ----

    private static List<string> EnumerateWavs(string directory) =>
        Directory.EnumerateFiles(directory, "*.wav")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Pre-encoded OGG files in <paramref name="directory"/> (copied through, not re-encoded).</summary>
    private static List<string> EnumerateOggs(string directory) =>
        Directory.EnumerateFiles(directory, "*.ogg")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static bool TryReadPlaylists(string path, out PlaylistConfig? playlists, out string errorMessage)
    {
        playlists = null;
        if (!File.Exists(path))
        {
            errorMessage = $"playlist file not found: {path}";
            return false;
        }

        if (!PlaylistFile.TryParse(File.ReadAllText(path), out playlists) || playlists is null)
        {
            errorMessage = $"could not parse playlists: {path}";
            return false;
        }

        errorMessage = "";
        return true;
    }

    private static void WriteAllText(string path, string contents)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(path, contents);
    }

    private static int Fail(TextWriter error, string message)
    {
        error.WriteLine($"error: {message}");
        return 1;
    }

    private static bool TryParseArgs(
        string[] args,
        string[] valueOptions,
        string[] flags,
        out ParsedArgs parsed,
        out string errorMessage)
    {
        var values = new HashSet<string>(valueOptions, StringComparer.OrdinalIgnoreCase);
        var flagSet = new HashSet<string>(flags, StringComparer.OrdinalIgnoreCase);
        parsed = new ParsedArgs();

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                parsed.Positional.Add(arg);
                continue;
            }

            if (flagSet.Contains(arg))
            {
                parsed.Options[arg] = "true";
            }
            else if (values.Contains(arg))
            {
                if (i + 1 >= args.Length)
                {
                    errorMessage = $"option {arg} requires a value.";
                    return false;
                }

                parsed.Options[arg] = args[++i];
            }
            else
            {
                errorMessage = $"unknown option '{arg}'.";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    private sealed class ParsedArgs
    {
        public List<string> Positional { get; } = new();
        public Dictionary<string, string> Options { get; } = new(StringComparer.OrdinalIgnoreCase);

        public bool Has(string name) => Options.ContainsKey(name);
        public string? Value(string name) => Options.TryGetValue(name, out var value) ? value : null;
    }
}

