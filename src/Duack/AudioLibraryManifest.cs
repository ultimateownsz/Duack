using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Duack;

/// <summary>
/// The checked-in manifest of an audio root: which sfx and track cues a content directory ships.
/// Browsers cannot enumerate directories, so a web host reads this file instead of scanning;
/// <c>duackcli scan</c> generates it from the two-directory layout. Hand edits are tolerated
/// (snake_case keys, missing lists read as empty, unknown fields survive a load→save cycle).
/// </summary>
public sealed class AudioLibraryManifest
{
    /// <summary>Schema stamp written by this build.</summary>
    public const int CurrentSchemaVersion = 2;

    /// <summary>
    /// Schema stamp for migrations. A missing stamp reads as <see cref="CurrentSchemaVersion"/>;
    /// a future stamp is preserved as-is rather than downgraded.
    /// </summary>
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>One-shot cue names (the SFX directory's contents).</summary>
    public List<string> Sfx { get; set; } = new();

    /// <summary>Track cue names (the Tracks directory's contents).</summary>
    public List<string> Tracks { get; set; } = new();

    /// <summary>
    /// Per-cue classification provenance (schema 2): the resolved role, what decided it, and the
    /// file's physical relative path - so a cue classified by tag is probed where the file is, not
    /// where its role would conventionally look. Absent in version 1 manifests: the sets then own
    /// everything, exactly as before.
    /// </summary>
    public Dictionary<string, AudioLibraryManifestEntry>? Entries { get; set; } = new();

    /// <summary>Unknown fields are preserved on a load→save cycle (forward compatibility).</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> ExtensionData { get; set; } = new();
}

/// <summary>One cue's resolved classification: the role, what decided it, and where the file is.</summary>
public sealed class AudioLibraryManifestEntry
{
    /// <summary>The resolved role (its wire string: <c>sfx</c> or <c>track</c>).</summary>
    public AudioRole Role { get; set; }

    /// <summary>What decided the role: <c>tag</c>, <c>playlist</c>, or <c>directory</c>.</summary>
    public ClassificationSource ClassifiedBy { get; set; }

    /// <summary>The file's physical relative path (e.g. <c>SFX/battle.wav</c> for a tagged track).</summary>
    public string Path { get; set; } = "";
}

/// <summary>
/// Wire format for <see cref="AudioLibraryManifest"/>, source-generated (not reflection) so AOT
/// web heads can read the manifest at runtime.
/// </summary>
public static class AudioLibraryManifestJson
{
    /// <summary>Serializes a manifest to indented snake_case JSON.</summary>
    public static string Serialize(AudioLibraryManifest manifest) =>
        JsonSerializer.Serialize(manifest, AudioLibraryManifestJsonContext.Default.AudioLibraryManifest);

    /// <summary>
    /// Parses a manifest document. Malformed JSON throws a <see cref="JsonException"/>; explicit
    /// null lists are normalized back to empty so consumers never see one.
    /// </summary>
    public static AudioLibraryManifest Deserialize(string json)
    {
        var manifest = JsonSerializer.Deserialize(json, AudioLibraryManifestJsonContext.Default.AudioLibraryManifest)
            ?? new AudioLibraryManifest();

        // A hand-edited "sfx": null must not reach consumers as a null list.
        manifest.Sfx ??= new List<string>();
        manifest.Tracks ??= new List<string>();
        manifest.Entries ??= new Dictionary<string, AudioLibraryManifestEntry>();
        return manifest;
    }
}

/// <summary>
/// Source-generated serialization metadata for <see cref="AudioLibraryManifest"/>. Source generation
/// rather than reflection because web heads build with <c>RunAOTCompilation</c>.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    WriteIndented = true)]
[JsonSerializable(typeof(AudioLibraryManifest))]
[JsonSerializable(typeof(AudioLibraryManifestEntry))]
[JsonSerializable(typeof(Dictionary<string, AudioLibraryManifestEntry>))]
internal partial class AudioLibraryManifestJsonContext : JsonSerializerContext;
