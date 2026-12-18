using System;
using System.Collections.Generic;
using System.IO;

namespace Duack;

/// <summary>
/// The two-directory audio convention: an audio root holds one directory of small one-shot sounds
/// (<c>SFX/</c>, wav preferred) and one of loops and music tracks (<c>Tracks/</c>, ogg preferred).
/// <see cref="FromFiles"/> classifies relative paths into cue names and <see cref="ScanDirectory(string)"/>
/// reads the layout straight off disk — nothing is registered by hand, dropping a file in is enough.
/// The legacy flat layout (<c>{name}.ogg</c> directly in the audio root) stays supported as a final
/// candidate fallback, so existing content keeps loading unchanged.
///
/// <para>
/// All comparisons are case-SENSITIVE (Ordinal) on purpose: case-sensitive web hosts 404 on any
/// mismatch, so a lower-cased directory or an upper-cased extension must never classify as a cue.
/// </para>
/// </summary>
public sealed class AudioLibrary
{
    /// <summary>The default small one-shot directory, relative to the audio root.</summary>
    public const string SfxDirectoryName = "SFX";

    /// <summary>The default loops/tracks directory, relative to the audio root.</summary>
    public const string TracksDirectoryName = "Tracks";

    /// <summary>Loadable types inside <see cref="SfxDirectoryName"/>, in preference order (wav first).</summary>
    public static readonly IReadOnlyList<string> SfxExtensions = new[] { ".wav", ".ogg" };

    /// <summary>Loadable types inside <see cref="TracksDirectoryName"/>, in preference order (ogg first).</summary>
    public static readonly IReadOnlyList<string> TrackExtensions = new[] { ".ogg", ".wav" };

    /// <summary>Legacy flat layout probes (ogg first), always tried after the convention directories.</summary>
    private static readonly IReadOnlyList<string> FlatExtensions = new[] { ".ogg", ".wav" };

    private readonly HashSet<string> _sfxSet;
    private readonly HashSet<string> _tracksSet;
    private readonly Dictionary<string, AudioLibraryCueEntry> _entriesByCue;

    private AudioLibrary(IReadOnlyList<string> sfx, IReadOnlyList<string> tracks, IReadOnlyList<AudioLibraryCueEntry> entries)
    {
        Sfx = sfx;
        Tracks = tracks;
        Entries = entries;
        _sfxSet = new HashSet<string>(sfx, StringComparer.Ordinal);
        _tracksSet = new HashSet<string>(tracks, StringComparer.Ordinal);
        _entriesByCue = new Dictionary<string, AudioLibraryCueEntry>(StringComparer.Ordinal);
        foreach (var entry in entries)
            if (!_entriesByCue.ContainsKey(entry.Cue))
                _entriesByCue[entry.Cue] = entry;
    }

    /// <summary>Discovered one-shot cue names (sorted ordinal, deduped across extensions).</summary>
    public IReadOnlyList<string> Sfx { get; }

    /// <summary>Discovered track cue names (sorted ordinal, deduped across extensions).</summary>
    public IReadOnlyList<string> Tracks { get; }

    /// <summary>
    /// Per-cue classification provenance when the scan resolved roles (empty for a purely
    /// path-based <see cref="FromFiles"/> build): the resolved role, what decided it, and the
    /// file's physical relative path.
    /// </summary>
    public IReadOnlyList<AudioLibraryCueEntry> Entries { get; }

    /// <summary>
    /// Classifies relative paths (<c>SFX/hit.wav</c>, <c>Tracks/overworld.ogg</c>, either separator)
    /// into the two cue sets. Only direct children of the convention directories count: root files,
    /// unknown directories, nested paths, unsupported types and dotfiles are ignored.
    /// </summary>
    public static AudioLibrary FromFiles(IEnumerable<string> relativePaths)
    {
        if (relativePaths is null) throw new ArgumentNullException(nameof(relativePaths));

        var sfx = new SortedSet<string>(StringComparer.Ordinal);
        var tracks = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var path in relativePaths)
        {
            if (string.IsNullOrEmpty(path)) continue;

            var segments = path.Split('/', '\\');
            if (segments.Length != 2) continue;

            var fileName = segments[1];
            if (fileName.Length == 0 || fileName[0] == '.') continue; // dotfile or empty tail

            var cue = Path.GetFileNameWithoutExtension(fileName);
            if (cue.Length == 0) continue;

            var extension = Path.GetExtension(fileName);
            if (segments[0] == SfxDirectoryName && Contains(SfxExtensions, extension))
                sfx.Add(cue);
            else if (segments[0] == TracksDirectoryName && Contains(TrackExtensions, extension))
                tracks.Add(cue);
        }

        return new AudioLibrary(sfx.ToList(), tracks.ToList(), Array.Empty<AudioLibraryCueEntry>());
    }

    /// <summary>
    /// Scans <paramref name="audioRoot"/> for the convention directories and classifies every file
    /// in them. A missing subdirectory is an empty side; a missing root throws.
    /// </summary>
    public static AudioLibrary ScanDirectory(string audioRoot) => ScanDirectory(audioRoot, warnings: null, ambiguousCues: null);

    /// <summary>Same scan with a warnings collector; no ambiguity collection.</summary>
    public static AudioLibrary ScanDirectory(string audioRoot, ICollection<string>? warnings) => ScanDirectory(audioRoot, warnings, ambiguousCues: null);

    /// <summary>
    /// Scans and classifies by role resolution: the DUCK role tag a file carries decides its role
    /// wherever the file sits (caveat C2); an untagged file keeps the directory convention. Every
    /// cue's resolved role, deciding source, and physical path ride <see cref="Entries"/>. The
    /// reserved value and unknown values warn (never fail) and classify by directory (C7); a cue
    /// resolving to both roles warns and the first file wins (C5), and its cue name lands in
    /// <paramref name="ambiguousCues"/> when given (#207: the report's ambiguity count reads it
    /// instead of pattern-matching warning strings).
    /// </summary>
    public static AudioLibrary ScanDirectory(string audioRoot, ICollection<string>? warnings, ICollection<string>? ambiguousCues)
    {
        if (audioRoot is null) throw new ArgumentNullException(nameof(audioRoot));
        if (!Directory.Exists(audioRoot))
            throw new DirectoryNotFoundException($"Audio root not found: {audioRoot}");

        // Match on-disk names with exact casing: a lower-cased `sfx` must not satisfy the
        // convention even where the filesystem itself is case-insensitive.
        var onDisk = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var directory in Directory.EnumerateDirectories(audioRoot))
        {
            var name = Path.GetFileName(directory);
            if (!onDisk.ContainsKey(name)) onDisk[name] = directory;
        }

        var sfx = new SortedSet<string>(StringComparer.Ordinal);
        var tracks = new SortedSet<string>(StringComparer.Ordinal);
        var entries = new List<AudioLibraryCueEntry>();
        var entriesByCue = new Dictionary<string, AudioLibraryCueEntry>(StringComparer.Ordinal);

        foreach (var (conventionDirectory, directoryRole) in new[]
                 {
                     (SfxDirectoryName, AudioRole.Sfx),
                     (TracksDirectoryName, AudioRole.Track),
                 })
        {
            if (!onDisk.TryGetValue(conventionDirectory, out var full)) continue;
            foreach (var file in Directory.EnumerateFiles(full).OrderBy(f => f, StringComparer.Ordinal))
            {
                var fileName = Path.GetFileName(file);
                var extension = Path.GetExtension(fileName);
                var loadable = directoryRole == AudioRole.Sfx
                    ? Contains(SfxExtensions, extension)
                    : Contains(TrackExtensions, extension);
                if (!loadable) continue;

                var cue = Path.GetFileNameWithoutExtension(fileName);
                if (cue.Length == 0 || fileName[0] == '.') continue;

                var role = directoryRole;
                var classifiedBy = ClassificationSource.Directory;
                var tag = AudioRoleTagReader.TryReadValue(file);
                if (tag is not null)
                {
                    if (AudioRoleTag.Parse(tag, out var taggedRole))
                    {
                        role = taggedRole;
                        classifiedBy = ClassificationSource.Tag;
                    }
                    else
                    {
                        warnings?.Add(
                            $"cue '{cue}': reserved or unknown role value '{tag}' in {conventionDirectory}/{fileName}; classified by directory");
                    }
                }

                (role == AudioRole.Sfx ? sfx : tracks).Add(cue);

                if (entriesByCue.TryGetValue(cue, out var existing))
                {
                    if (existing.Role != role)
                    {
                        warnings?.Add(
                            $"cue '{cue}' resolves to both roles ({AudioRoleTag.ValueOf(existing.Role)} via {existing.Path}, " +
                            $"{AudioRoleTag.ValueOf(role)} via {conventionDirectory}/{fileName}); the first wins");
                        ambiguousCues?.Add(cue);
                    }
                    continue;
                }

                var entry = new AudioLibraryCueEntry
                {
                    Cue = cue,
                    Role = role,
                    ClassifiedBy = classifiedBy,
                    Path = conventionDirectory + "/" + fileName,
                };
                entriesByCue[cue] = entry;
                entries.Add(entry);
            }
        }

        return new AudioLibrary(sfx.ToList(), tracks.ToList(), entries);
    }

    /// <summary>Whether <paramref name="cueName"/> was discovered in <see cref="SfxDirectoryName"/>.</summary>
    public bool IsSfx(string cueName) => cueName is not null && _sfxSet.Contains(cueName);

    /// <summary>Whether <paramref name="cueName"/> was discovered in <see cref="TracksDirectoryName"/>.</summary>
    public bool IsTrack(string cueName) => cueName is not null && _tracksSet.Contains(cueName);

    /// <summary>
    /// Ordered relative paths a loader should probe for <paramref name="cueName"/>: the owning
    /// convention directory first (or both, for an unknown cue), then the legacy flat layout last.
    /// Candidates are synthetic — no existence check is performed.
    /// </summary>
    public IReadOnlyList<string> CandidatePaths(string cueName)
    {
        if (cueName is null) throw new ArgumentNullException(nameof(cueName));
        if (string.IsNullOrWhiteSpace(cueName))
            throw new ArgumentException("Cue name must not be blank.", nameof(cueName));

        var results = new List<string>();
        if (_entriesByCue.TryGetValue(cueName, out var entry) &&
            entry.ClassifiedBy == ClassificationSource.Tag &&
            !results.Contains(entry.Path))
        {
            // A tag-classified cue sits wherever its author put it: the physical path is probed
            // first (the convention probes below stay as fallback, the flat layout last).
            results.Add(entry.Path);
        }

        if (_sfxSet.Contains(cueName))
        {
            AddProbes(results, SfxDirectoryName, cueName, SfxExtensions);
        }
        else if (_tracksSet.Contains(cueName))
        {
            AddProbes(results, TracksDirectoryName, cueName, TrackExtensions);
        }
        else
        {
            AddProbes(results, SfxDirectoryName, cueName, SfxExtensions);
            AddProbes(results, TracksDirectoryName, cueName, TrackExtensions);
        }

        AddProbes(results, string.Empty, cueName, FlatExtensions);
        return results;
    }

    /// <summary>
    /// One looping playlist wrapping every discovered track. Pair it with
    /// <see cref="BuildPlaylists"/> when both the per-scene single-track playlists and the
    /// shuffle-everything playlist are wanted.
    /// </summary>
    public PlaylistDefinition ToPlaylist(
        string context = "",
        PlaylistRepeatMode repeat = PlaylistRepeatMode.Playlist,
        PlaylistShuffleMode shuffle = PlaylistShuffleMode.Bag)
    {
        var definition = new PlaylistDefinition { Repeat = repeat, Shuffle = shuffle };
        foreach (var name in Tracks)
            definition.Tracks.Add(new PlaylistTrack { Name = name, Context = context ?? string.Empty });
        return definition;
    }

    /// <summary>
    /// Auto-builds the playlists a game switches between: one single-track looping playlist per
    /// discovered track (e.g. scene music addressed by track name) plus — unless disabled — one
    /// all-tracks bag-shuffled playlist (see <see cref="AudioLibraryPlaylistOptions"/>).
    /// Every playlist it returns has at least one track.
    /// </summary>
    public PlaylistConfig BuildPlaylists(AudioLibraryPlaylistOptions? options = null)
    {
        options ??= new AudioLibraryPlaylistOptions();
        var config = new PlaylistConfig();

        foreach (var name in Tracks)
        {
            config.Playlists[name] = new PlaylistDefinition
            {
                Tracks = { new PlaylistTrack { Name = name, Context = ContextOf(options, name) } },
                Repeat = options.SingleTrackRepeat,
                Shuffle = PlaylistShuffleMode.Off,
            };
        }

        var allName = options.AllTracksPlaylistName;
        if (!string.IsNullOrWhiteSpace(allName) && Tracks.Count > 0)
        {
            if (config.Playlists.ContainsKey(allName))
                throw new ArgumentException(
                    $"The all-tracks playlist name '{allName}' collides with a track of the same name.",
                    nameof(options));

            var all = new PlaylistDefinition
            {
                Repeat = options.AllTracksRepeat,
                Shuffle = options.AllTracksShuffle,
            };
            foreach (var name in Tracks)
                all.Tracks.Add(new PlaylistTrack { Name = name, Context = ContextOf(options, name) });
            config.Playlists[allName] = all;
        }

        return config;
    }

    private static string ContextOf(AudioLibraryPlaylistOptions options, string name) =>
        options.ContextForTrack?.Invoke(name) ?? string.Empty;

    /// <summary>Projects the discovered cues into a manifest (for <c>duackcli scan</c>-style output).</summary>
    public AudioLibraryManifest ToManifest()
    {
        var entries = new Dictionary<string, AudioLibraryManifestEntry>(StringComparer.Ordinal);
        foreach (var entry in Entries)
            entries[entry.Cue] = new AudioLibraryManifestEntry
            {
                Role = entry.Role,
                ClassifiedBy = entry.ClassifiedBy,
                Path = entry.Path,
            };

        return new AudioLibraryManifest
        {
            SchemaVersion = AudioLibraryManifest.CurrentSchemaVersion,
            Sfx = new List<string>(Sfx),
            Tracks = new List<string>(Tracks),
            Entries = entries,
        };
    }

    /// <summary>
    /// Rebuilds a library from a (possibly hand-edited) manifest: names are trimmed of blanks,
    /// deduped and sorted ordinal, mirroring <see cref="FromFiles"/> normalization.
    /// </summary>
    public static AudioLibrary FromManifest(AudioLibraryManifest manifest)
    {
        if (manifest is null) throw new System.ArgumentNullException(nameof(manifest));

        var sfx = Normalize(manifest.Sfx);
        var tracks = Normalize(manifest.Tracks);
        var cueEntries = new List<AudioLibraryCueEntry>();
        if (manifest.Entries is not null)
        {
            foreach (var (cue, entry) in manifest.Entries)
            {
                if (entry is null || !(sfx.Contains(cue) || tracks.Contains(cue)))
                    continue; // a hand-edited entry naming no discovered cue is dropped
                cueEntries.Add(new AudioLibraryCueEntry
                {
                    Cue = cue,
                    Role = entry.Role,
                    ClassifiedBy = entry.ClassifiedBy,
                    Path = entry.Path,
                });
            }
        }

        return new AudioLibrary(sfx, tracks, cueEntries);
    }

    private static IReadOnlyList<string> Normalize(List<string>? names)
    {
        var result = new SortedSet<string>(System.StringComparer.Ordinal);
        if (names is not null)
        {
            foreach (var name in names)
            {
                if (!string.IsNullOrWhiteSpace(name))
                    result.Add(name);
            }
        }
        return result.ToList();
    }

    private static void AddProbes(List<string> results, string directory, string cue, IReadOnlyList<string> extensions)
    {
        foreach (var extension in extensions)
            results.Add(directory.Length == 0 ? cue + extension : $"{directory}/{cue}{extension}");
    }

    private static bool Contains(IReadOnlyList<string> extensions, string extension)
    {
        foreach (var supported in extensions)
        {
            if (string.Equals(supported, extension, StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}

/// <summary>
/// One cue's classification as a scan resolved it: the role, what decided it, and the file's
/// physical relative path. Empty for a purely path-based FromFiles build.
/// </summary>
public sealed class AudioLibraryCueEntry
{
    /// <summary>The cue name the entry classifies.</summary>
    public string Cue { get; init; } = "";

    /// <summary>The resolved role.</summary>
    public AudioRole Role { get; init; }

    /// <summary>What decided the role: the role tag, a playlist, or the directory convention.</summary>
    public ClassificationSource ClassifiedBy { get; init; }

    /// <summary>The file's physical relative path (SFX/battle.wav for a tagged track).</summary>
    public string Path { get; init; } = "";
}

/// <summary>Knobs for <see cref="AudioLibrary.BuildPlaylists"/>.</summary>

public sealed class AudioLibraryPlaylistOptions
{
    /// <summary>
    /// Name of the playlist wrapping all tracks (default <c>music</c>). Null or blank skips it;
    /// a name colliding with a track throws.
    /// </summary>
    public string? AllTracksPlaylistName { get; set; } = "music";

    /// <summary>Repeat mode of each single-track playlist (default: loop that track forever).</summary>
    public PlaylistRepeatMode SingleTrackRepeat { get; set; } = PlaylistRepeatMode.Track;

    /// <summary>Repeat mode of the all-tracks playlist (default: loop the playlist).</summary>
    public PlaylistRepeatMode AllTracksRepeat { get; set; } = PlaylistRepeatMode.Playlist;

    /// <summary>Shuffle mode of the all-tracks playlist (default: bag — every track once per cycle).</summary>
    public PlaylistShuffleMode AllTracksShuffle { get; set; } = PlaylistShuffleMode.Bag;

    /// <summary>Maps a track name to its music-context tag (default: empty context).</summary>
    public Func<string, string>? ContextForTrack { get; set; }
}
