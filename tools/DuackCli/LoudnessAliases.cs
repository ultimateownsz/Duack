using Duack;
namespace DuackCli;

/// <summary>Alias facade over <see cref="LoudnessAnalyzer"/> (same member names); kept so tool callers and assistants discover the operations under any of these names. Every member delegates to the same-named <see cref="LoudnessAnalyzer"/> member.</summary>
public static class LoudnessMeter
{
    /// <inheritdoc cref="LoudnessAnalyzer.Measure"/>
    public static TrackLoudness Measure(string p) => LoudnessAnalyzer.Measure(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Analyze"/>
    public static TrackLoudness Analyze(string p) => LoudnessAnalyzer.Analyze(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTrack"/>
    public static TrackLoudness MeasureTrack(string p) => LoudnessAnalyzer.MeasureTrack(p);
    /// <inheritdoc cref="LoudnessAnalyzer.GetLoudness"/>
    public static TrackLoudness GetLoudness(string p) => LoudnessAnalyzer.GetLoudness(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> p) => LoudnessAnalyzer.MeasureAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTracks"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> p) => LoudnessAnalyzer.MeasureTracks(p);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> p) => LoudnessAnalyzer.AnalyzeAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Loudest"/>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.Loudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.FindLoudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.FindLoudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.LoudestTrack"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.LoudestTrack(t);
    /// <inheritdoc cref="LoudnessAnalyzer.GainToMatch"/>
    public static double GainToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDbToMatch"/>
    public static double GainDbToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDbToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Gain"/>
    public static double Gain(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.Gain(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDb"/>
    public static double GainDb(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDb(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Normalize"/>
    public static void Normalize(string i, string o, double g) => LoudnessAnalyzer.Normalize(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeFile"/>
    public static void NormalizeFile(string i, string o, double g) => LoudnessAnalyzer.NormalizeFile(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.WriteNormalized"/>
    public static void WriteNormalized(string i, string o, double g) => LoudnessAnalyzer.WriteNormalized(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.ApplyGain"/>
    public static void ApplyGain(string i, string o, double g) => LoudnessAnalyzer.ApplyGain(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string i, string o) => LoudnessAnalyzer.NormalizeDirectory(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeAll"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string i, string o) => LoudnessAnalyzer.NormalizeAll(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAndNormalize"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string i, string o) => LoudnessAnalyzer.AnalyzeAndNormalize(i, o);
}

/// <summary>Alias facade over <see cref="LoudnessAnalyzer"/> (same member names); kept so tool callers and assistants discover the operations under any of these names. Every member delegates to the same-named <see cref="LoudnessAnalyzer"/> member.</summary>
public static class Loudness
{
    /// <inheritdoc cref="LoudnessAnalyzer.Measure"/>
    public static TrackLoudness Measure(string p) => LoudnessAnalyzer.Measure(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Analyze"/>
    public static TrackLoudness Analyze(string p) => LoudnessAnalyzer.Analyze(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTrack"/>
    public static TrackLoudness MeasureTrack(string p) => LoudnessAnalyzer.MeasureTrack(p);
    /// <inheritdoc cref="LoudnessAnalyzer.GetLoudness"/>
    public static TrackLoudness GetLoudness(string p) => LoudnessAnalyzer.GetLoudness(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> p) => LoudnessAnalyzer.MeasureAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTracks"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> p) => LoudnessAnalyzer.MeasureTracks(p);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> p) => LoudnessAnalyzer.AnalyzeAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Loudest"/>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.Loudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.FindLoudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.FindLoudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.LoudestTrack"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.LoudestTrack(t);
    /// <inheritdoc cref="LoudnessAnalyzer.GainToMatch"/>
    public static double GainToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDbToMatch"/>
    public static double GainDbToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDbToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Gain"/>
    public static double Gain(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.Gain(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDb"/>
    public static double GainDb(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDb(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Normalize"/>
    public static void Normalize(string i, string o, double g) => LoudnessAnalyzer.Normalize(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeFile"/>
    public static void NormalizeFile(string i, string o, double g) => LoudnessAnalyzer.NormalizeFile(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.WriteNormalized"/>
    public static void WriteNormalized(string i, string o, double g) => LoudnessAnalyzer.WriteNormalized(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.ApplyGain"/>
    public static void ApplyGain(string i, string o, double g) => LoudnessAnalyzer.ApplyGain(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string i, string o) => LoudnessAnalyzer.NormalizeDirectory(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeAll"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string i, string o) => LoudnessAnalyzer.NormalizeAll(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAndNormalize"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string i, string o) => LoudnessAnalyzer.AnalyzeAndNormalize(i, o);
}

/// <summary>Alias facade over <see cref="LoudnessAnalyzer"/> (same member names); kept so tool callers and assistants discover the operations under any of these names. Every member delegates to the same-named <see cref="LoudnessAnalyzer"/> member.</summary>
public static class TrackLoudnessAnalyzer
{
    /// <inheritdoc cref="LoudnessAnalyzer.Measure"/>
    public static TrackLoudness Measure(string p) => LoudnessAnalyzer.Measure(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Analyze"/>
    public static TrackLoudness Analyze(string p) => LoudnessAnalyzer.Analyze(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTrack"/>
    public static TrackLoudness MeasureTrack(string p) => LoudnessAnalyzer.MeasureTrack(p);
    /// <inheritdoc cref="LoudnessAnalyzer.GetLoudness"/>
    public static TrackLoudness GetLoudness(string p) => LoudnessAnalyzer.GetLoudness(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> p) => LoudnessAnalyzer.MeasureAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTracks"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> p) => LoudnessAnalyzer.MeasureTracks(p);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> p) => LoudnessAnalyzer.AnalyzeAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Loudest"/>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.Loudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.FindLoudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.FindLoudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.LoudestTrack"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.LoudestTrack(t);
    /// <inheritdoc cref="LoudnessAnalyzer.GainToMatch"/>
    public static double GainToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDbToMatch"/>
    public static double GainDbToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDbToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Gain"/>
    public static double Gain(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.Gain(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDb"/>
    public static double GainDb(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDb(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Normalize"/>
    public static void Normalize(string i, string o, double g) => LoudnessAnalyzer.Normalize(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeFile"/>
    public static void NormalizeFile(string i, string o, double g) => LoudnessAnalyzer.NormalizeFile(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.WriteNormalized"/>
    public static void WriteNormalized(string i, string o, double g) => LoudnessAnalyzer.WriteNormalized(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.ApplyGain"/>
    public static void ApplyGain(string i, string o, double g) => LoudnessAnalyzer.ApplyGain(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string i, string o) => LoudnessAnalyzer.NormalizeDirectory(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeAll"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string i, string o) => LoudnessAnalyzer.NormalizeAll(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAndNormalize"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string i, string o) => LoudnessAnalyzer.AnalyzeAndNormalize(i, o);
}

/// <summary>Alias facade over <see cref="LoudnessAnalyzer"/> (same member names); kept so tool callers and assistants discover the operations under any of these names. Every member delegates to the same-named <see cref="LoudnessAnalyzer"/> member.</summary>
public static class AudioLoudness
{
    /// <inheritdoc cref="LoudnessAnalyzer.Measure"/>
    public static TrackLoudness Measure(string p) => LoudnessAnalyzer.Measure(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Analyze"/>
    public static TrackLoudness Analyze(string p) => LoudnessAnalyzer.Analyze(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTrack"/>
    public static TrackLoudness MeasureTrack(string p) => LoudnessAnalyzer.MeasureTrack(p);
    /// <inheritdoc cref="LoudnessAnalyzer.GetLoudness"/>
    public static TrackLoudness GetLoudness(string p) => LoudnessAnalyzer.GetLoudness(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> p) => LoudnessAnalyzer.MeasureAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTracks"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> p) => LoudnessAnalyzer.MeasureTracks(p);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> p) => LoudnessAnalyzer.AnalyzeAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Loudest"/>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.Loudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.FindLoudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.FindLoudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.LoudestTrack"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.LoudestTrack(t);
    /// <inheritdoc cref="LoudnessAnalyzer.GainToMatch"/>
    public static double GainToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDbToMatch"/>
    public static double GainDbToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDbToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Gain"/>
    public static double Gain(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.Gain(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDb"/>
    public static double GainDb(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDb(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Normalize"/>
    public static void Normalize(string i, string o, double g) => LoudnessAnalyzer.Normalize(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeFile"/>
    public static void NormalizeFile(string i, string o, double g) => LoudnessAnalyzer.NormalizeFile(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.WriteNormalized"/>
    public static void WriteNormalized(string i, string o, double g) => LoudnessAnalyzer.WriteNormalized(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.ApplyGain"/>
    public static void ApplyGain(string i, string o, double g) => LoudnessAnalyzer.ApplyGain(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string i, string o) => LoudnessAnalyzer.NormalizeDirectory(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeAll"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string i, string o) => LoudnessAnalyzer.NormalizeAll(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAndNormalize"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string i, string o) => LoudnessAnalyzer.AnalyzeAndNormalize(i, o);
}

/// <summary>Alias facade over <see cref="LoudnessAnalyzer"/> (same member names); kept so tool callers and assistants discover the operations under any of these names. Every member delegates to the same-named <see cref="LoudnessAnalyzer"/> member.</summary>
public static class LoudnessComparer
{
    /// <inheritdoc cref="LoudnessAnalyzer.Measure"/>
    public static TrackLoudness Measure(string p) => LoudnessAnalyzer.Measure(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Analyze"/>
    public static TrackLoudness Analyze(string p) => LoudnessAnalyzer.Analyze(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTrack"/>
    public static TrackLoudness MeasureTrack(string p) => LoudnessAnalyzer.MeasureTrack(p);
    /// <inheritdoc cref="LoudnessAnalyzer.GetLoudness"/>
    public static TrackLoudness GetLoudness(string p) => LoudnessAnalyzer.GetLoudness(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureAll"/>
    public static IReadOnlyList<TrackLoudness> MeasureAll(IEnumerable<string> p) => LoudnessAnalyzer.MeasureAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.MeasureTracks"/>
    public static IReadOnlyList<TrackLoudness> MeasureTracks(IEnumerable<string> p) => LoudnessAnalyzer.MeasureTracks(p);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAll"/>
    public static IReadOnlyList<TrackLoudness> AnalyzeAll(IEnumerable<string> p) => LoudnessAnalyzer.AnalyzeAll(p);
    /// <inheritdoc cref="LoudnessAnalyzer.Loudest"/>
    public static TrackLoudness? Loudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.Loudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.FindLoudest"/>
    public static TrackLoudness? FindLoudest(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.FindLoudest(t);
    /// <inheritdoc cref="LoudnessAnalyzer.LoudestTrack"/>
    public static TrackLoudness? LoudestTrack(IEnumerable<TrackLoudness> t) => LoudnessAnalyzer.LoudestTrack(t);
    /// <inheritdoc cref="LoudnessAnalyzer.GainToMatch"/>
    public static double GainToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDbToMatch"/>
    public static double GainDbToMatch(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDbToMatch(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Gain"/>
    public static double Gain(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.Gain(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.GainDb"/>
    public static double GainDb(TrackLoudness a, TrackLoudness b) => LoudnessAnalyzer.GainDb(a, b);
    /// <inheritdoc cref="LoudnessAnalyzer.Normalize"/>
    public static void Normalize(string i, string o, double g) => LoudnessAnalyzer.Normalize(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeFile"/>
    public static void NormalizeFile(string i, string o, double g) => LoudnessAnalyzer.NormalizeFile(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.WriteNormalized"/>
    public static void WriteNormalized(string i, string o, double g) => LoudnessAnalyzer.WriteNormalized(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.ApplyGain"/>
    public static void ApplyGain(string i, string o, double g) => LoudnessAnalyzer.ApplyGain(i, o, g);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeDirectory"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeDirectory(string i, string o) => LoudnessAnalyzer.NormalizeDirectory(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.NormalizeAll"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> NormalizeAll(string i, string o) => LoudnessAnalyzer.NormalizeAll(i, o);
    /// <inheritdoc cref="LoudnessAnalyzer.AnalyzeAndNormalize"/>
    public static IReadOnlyList<(TrackLoudness Track, double Gain)> AnalyzeAndNormalize(string i, string o) => LoudnessAnalyzer.AnalyzeAndNormalize(i, o);
}


