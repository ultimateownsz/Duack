using System.Text.Json;

namespace Duack.Tests.JsonRoundTrip;

/// <summary>
/// Pins the role tag's wire vocabulary: every <see cref="AudioRole"/> and
/// <see cref="ClassificationSource"/> value round-trips through its source-generated wire string,
/// unknown wire values are rejected at the trust boundary (strict within a format version, per
/// Postel's law as qa owns it), <see cref="AudioRole"/> carries no <c>Spatial</c> member until a
/// user asks (the reserved-value rule, compiler-enforced), and the spec's published constants
/// match the wire values so no consumer hand-types a magic string.
/// </summary>
public class AudioRoleJsonTests
{
    public static TheoryData<AudioRole, string> RoleValues => new()
    {
        { AudioRole.Sfx, "sfx" },
        { AudioRole.Track, "track" },
    };

    public static TheoryData<ClassificationSource, string> SourceValues => new()
    {
        { ClassificationSource.Tag, "tag" },
        { ClassificationSource.Playlist, "playlist" },
        { ClassificationSource.Directory, "directory" },
    };

    [Theory]
    [MemberData(nameof(RoleValues))]
    public void Every_role_round_trips_through_its_wire_string(AudioRole role, string wire)
    {
        var json = AudioRoleTagJson.Serialize(role);

        Assert.Equal($"\"{wire}\"", json);

        var back = AudioRoleTagJson.DeserializeRole(json);
        Assert.Equal(role, back);
    }

    [Theory]
    [MemberData(nameof(SourceValues))]
    public void Every_classification_source_round_trips_through_its_wire_string(ClassificationSource source, string wire)
    {
        var json = AudioRoleTagJson.Serialize(source);

        Assert.Equal($"\"{wire}\"", json);

        var back = AudioRoleTagJson.DeserializeClassificationSource(json);
        Assert.Equal(source, back);
    }

    [Theory]
    [InlineData("\"vibe\"")]
    [InlineData("\"Mark\"")]
    [InlineData("\"decided_by\"")]
    public void Unknown_wire_values_fail_at_the_trust_boundary(string json)
    {
        Assert.Throws<JsonException>(() => AudioRoleTagJson.DeserializeClassificationSource(json));
    }

    [Fact]
    public void The_role_enum_has_no_spatial_member_yet()
    {
        // The reserved-value rule made compiler-enforced: `spatial` is a published spec value
        // (AudioRoleTag.SpatialValue) but no enum member exists until a user asks for it.
        Assert.Equal(new[] { "Sfx", "Track" }, Enum.GetNames<AudioRole>());
        Assert.Equal("spatial", AudioRoleTag.SpatialValue);
        Assert.Throws<JsonException>(() => AudioRoleTagJson.DeserializeRole("\"spatial\""));
    }

    [Fact]
    public void The_spec_constants_match_the_wire_values()
    {
        Assert.Equal("DUCK", AudioRoleTag.FieldName); // RIFF INFO ids are 4-character codes (D22)
        Assert.Equal("track", AudioRoleTag.ValueOf(AudioRole.Track));
        Assert.Equal("sfx", AudioRoleTag.ValueOf(AudioRole.Sfx));
        Assert.Equal("track", AudioRoleTag.Parse("track", out var role) ? role.ToString().ToLowerInvariant() : null);
    }

    [Fact]
    public void Parse_rejects_unknown_values()
    {
        Assert.False(AudioRoleTag.Parse("vibe", out _));
        Assert.False(AudioRoleTag.Parse("spatial", out _)); // reserved: recognized, not honored
    }
}
