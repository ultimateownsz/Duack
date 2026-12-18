using System.Text.Json;
using System.Text.Json.Serialization;

namespace Duack;

/// <summary>
/// What a cue is: the resolved outcome of the classification chain (role tag, then playlist, then
/// directory convention). A spatial role is deliberately absent until a user asks for it: the
/// reserved spec value lives in <see cref="AudioRoleTag.SpatialValue"/>, not the enum.
/// </summary>
[JsonConverter(typeof(AudioRoleJsonConverter))]
public enum AudioRole
{
    /// <summary>A one-shot sound effect (the SFX path: per-cue plays, no music treatment).</summary>
    Sfx,

    /// <summary>A music track (the music path: playlists, crossfade, looping).</summary>
    Track,
}

/// <summary>How a cue got its role - the manifest's provenance (<c>classified_by</c>).</summary>
[JsonConverter(typeof(ClassificationSourceJsonConverter))]
public enum ClassificationSource
{
    /// <summary>The embedded <c>DUACK</c> role tag in the file decided.</summary>
    Tag,

    /// <summary>A playlist naming the file decided (convert's song set).</summary>
    Playlist,

    /// <summary>The two-directory convention decided (the default for untagged files).</summary>
    Directory,
}

/// <summary>
/// The published <c>DUACK</c> role tag spec constants: the field name and the role values, in one
/// definition shared by the core reader, the CLI, and any third-party tool implementing the spec -
/// nobody hand-types a magic string from the spec page.
/// </summary>
public static class AudioRoleTag
{
    /// <summary>The role tag's field name in a WAV <c>LIST/INFO</c> chunk or an OGG Vorbis comment.</summary>
    public const string FieldName = "DUCK";

    /// <summary>The field name as ASCII bytes, for chunk-header comparisons.</summary>
    public static ReadOnlySpan<byte> FieldNameUtf8 => "DUCK"u8;

    /// <summary>
    /// The reserved-but-unhonored role value: a file carrying it classifies by directory exactly
    /// as an untagged file and the scan warns (the unknown-value rule proven on disk).
    /// </summary>
    public const string SpatialValue = "spatial";

    /// <summary>The wire value of a role (the enum's snake_case JSON name).</summary>
    public static string ValueOf(AudioRole role) => role switch
    {
        AudioRole.Sfx => "sfx",
        AudioRole.Track => "track",
        _ => throw new System.ArgumentOutOfRangeException(nameof(role)),
    };

    /// <summary>
    /// Parses a role value from a tag or a manifest. Unknown values - including the reserved
    /// <see cref="SpatialValue"/> - return false; the caller warns and falls back, never fails.
    /// </summary>
    public static bool Parse(string? value, out AudioRole role)
    {
        switch (value)
        {
            case "track":
                role = AudioRole.Track;
                return true;
            case "sfx":
                role = AudioRole.Sfx;
                return true;
            default:
                role = AudioRole.Sfx;
                return false;
        }
    }
}

/// <summary>
/// Wire strings for <see cref="AudioRole"/>: snake_case names, integers rejected (strict within
/// a format version). Derived class because the attribute-usable constructor must bake in the
/// naming policy for the source-generated, AOT-safe context.
/// </summary>
public sealed class AudioRoleJsonConverter() :
    JsonStringEnumConverter<AudioRole>(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false);

/// <summary>
/// Wire strings for <see cref="ClassificationSource"/>: snake_case names, integers rejected.
/// </summary>
public sealed class ClassificationSourceJsonConverter() :
    JsonStringEnumConverter<ClassificationSource>(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false);

/// <summary>
/// Source-generated serialization metadata for the role tag's wire vocabulary, so enum values and
/// manifest entries serialize as their snake_case strings under AOT web heads. Strict within a
/// format version: an unknown wire value throws a <see cref="System.Text.Json.JsonException"/>
/// at the trust boundary.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    WriteIndented = true)]
[JsonSerializable(typeof(AudioRole))]
[JsonSerializable(typeof(ClassificationSource))]
internal partial class AudioRoleTagJsonContext : JsonSerializerContext;

/// <summary>
/// Wire format for the role tag's enums, mirroring <see cref="AudioLibraryManifestJson"/>: public
/// face over the source-generated context. Malformed values throw a
/// <see cref="System.Text.Json.JsonException"/> at the trust boundary.
/// </summary>
public static class AudioRoleTagJson
{
    /// <summary>Serializes a role to its snake_case wire string.</summary>
    public static string Serialize(AudioRole role) =>
        System.Text.Json.JsonSerializer.Serialize(role, AudioRoleTagJsonContext.Default.AudioRole);

    /// <summary>Serializes a classification source to its snake_case wire string.</summary>
    public static string Serialize(ClassificationSource source) =>
        System.Text.Json.JsonSerializer.Serialize(source, AudioRoleTagJsonContext.Default.ClassificationSource);

    /// <summary>Parses a role wire string; unknown values throw at the trust boundary.</summary>
    public static AudioRole DeserializeRole(string json) =>
        System.Text.Json.JsonSerializer.Deserialize(json, AudioRoleTagJsonContext.Default.AudioRole);

    /// <summary>Parses a classification source wire string; unknown values throw.</summary>
    public static ClassificationSource DeserializeClassificationSource(string json) =>
        System.Text.Json.JsonSerializer.Deserialize(json, AudioRoleTagJsonContext.Default.ClassificationSource);
}
