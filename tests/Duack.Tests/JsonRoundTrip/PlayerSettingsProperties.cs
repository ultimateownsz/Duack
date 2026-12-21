using System.Text.Json;
using System.Text.Json.Nodes;
using Duack;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Duack.Tests.JsonRoundTrip;

/// <summary>
/// FsCheck generators for the player-settings store (experiment 12, issue #237): arbitrary
/// audio pairs plus arbitrary caller-defined <see cref="JsonElement"/> values. FsCheck prints
/// the replay seed on failure, so any CI failure reproduces locally. Generated strings are
/// built from valid scalar code points only: lone surrogates are not representable as valid
/// JSON, a documented unsupported shape rather than a round-trip bug.
/// </summary>
public static class PlayerSettingsArbitrary
{
    /// <summary>Unicode strings FsCheck cannot reach through the C# default arbitraries:
    /// ASCII printable, Latin-1 and symbols, and the BMP beyond the surrogate block - valid
    /// scalar code points, so every generated string is JSON-representable.</summary>
    public static Gen<string> JsonSafeString() =>
        from count in Gen.Choose(0, 12)
        from chars in Gen.ListOf(
            Gen.Frequency(
                Tuple.Create(6, Gen.Choose(32, 126)),
                Tuple.Create(2, Gen.Choose(0xA0, 0x7FF)),
                Tuple.Create(2, Gen.Choose(0x800, 0xD7FF)),
                Tuple.Create(1, Gen.Choose(0xE000, 0xFFFD)))
            .Select(cp => (char)cp))
        select new string(chars.ToArray());

    /// <summary>The audio floats the store can persist: finite, within the persisted [0, 1]
    /// range plus negatives to prove sign survives. Generating NaN/Infinity would test JSON's
    /// inability to carry them - a documented unsupported shape, not round-trip identity.</summary>
    public static Arbitrary<float> UnitFloat() =>
        (from sign in Gen.Choose(0, 1)
         from thousandths in Gen.Choose(0, 1000)
         select sign == 1 ? thousandths / 1000f : -thousandths / 1000f).ToArbitrary();

    /// <summary>Finite crossfade seconds inside the persisted clamp range.</summary>
    public static Arbitrary<float> CrossfadeSeconds() =>
        (from tenths in Gen.Choose(1, 100) select tenths / 10f).ToArbitrary();

    private static Gen<bool> Bool() =>
        Gen.Choose(0, 1).Select(i => i == 1);

    private static Gen<double> FiniteDouble() =>
        Gen.Frequency(
            Tuple.Create(4, from milli in Gen.Choose(-1_000_000, 1_000_000) select milli / 1000.0),
            Tuple.Create(1, Gen.Elements(
                double.MinValue, double.MaxValue, double.Epsilon, -0.0, 0.0,
                double.MinValue / 2, double.MaxValue / 2)));

    private static Gen<JsonNode?> JsonValue(int depth) =>
        Gen.Frequency(
            Tuple.Create(4, Gen.Constant<JsonNode?>(null)),
            Tuple.Create(4, Bool().Select(b => (JsonNode?)JsonValue.Create(b))),
            Tuple.Create(3, Gen.Elements(
                long.MinValue, long.MaxValue, 0L, -1L, 1L, long.MinValue / 2, long.MaxValue / 2)
                .Select(l => (JsonNode?)JsonValue.Create(l))),
            Tuple.Create(3, Gen.Choose(int.MinValue, int.MaxValue).Select(i => (JsonNode?)JsonValue.Create(i))),
            Tuple.Create(4, FiniteDouble().Select(d => (JsonNode?)JsonValue.Create(d))),
            Tuple.Create(5, JsonSafeString().Select(s => (JsonNode?)JsonValue.Create(s))),
            depth > 0
                ? Tuple.Create(3, JsonObject(depth - 1).Select(o => (JsonNode?)o))
                : Tuple.Create(0, Gen.Constant<JsonNode?>(null)),
            depth > 0
                ? Tuple.Create(2, Gen.ListOf(JsonValue(depth - 1))
                    .Select(l => (JsonNode?)new JsonArray(l.ToArray())))
                : Tuple.Create(0, Gen.Constant<JsonNode?>(null)));

    private static Gen<JsonObject> JsonObject(int depth) =>
        from pairs in Gen.ListOf(
            from key in JsonSafeString()
            from value in JsonValue(depth)
            select (key, value))
        select new JsonObject(pairs
            .GroupBy(p => p.key, StringComparer.Ordinal)
            .Select(g => KeyValuePair.Create(g.Key, g.Last().value)));

    /// <summary>Caller-defined values as the store persists them: a generated JSON object's
    /// entries as <see cref="JsonElement"/>s, mixed shapes included.</summary>
    public static Arbitrary<Dictionary<string, JsonElement>> CallerValues() =>
        JsonObject(2).Select(o => o.ToDictionary(
            kv => kv.Key,
            kv => JsonSerializer.SerializeToElement<JsonNode?>(kv.Value))).ToArbitrary();

    /// <summary>The arbitrary store: audio pair plus schema stamp plus caller values.</summary>
    public static Arbitrary<PlayerAudioSettings> Store() =>
        (from master in UnitFloat().Generator
         from music in UnitFloat().Generator
         from sfx in UnitFloat().Generator
         from crossfade in CrossfadeSeconds().Generator
         from version in Gen.Choose(1, int.MaxValue)
         from values in CallerValues().Generator
         select new PlayerAudioSettings
         {
             MasterVolume = master,
             MusicMasterVolume = music,
             SfxMasterVolume = sfx,
             CrossfadeSeconds = crossfade,
             SchemaVersion = version,
             CallerValues = values,
         }).ToArbitrary();
}

/// <summary>A string the store can actually persist: unicode, punctuation, whitespace - built
/// from valid scalar code points. A separate type so the class-wide string default stays
/// untouched for hostile-input properties, where any bytes are the point.</summary>
public sealed record JsonSafeText(string Value);

public static class JsonSafeTextArbitrary
{
    public static Arbitrary<JsonSafeText> JsonSafeText() =>
        PlayerSettingsArbitrary.JsonSafeString().Select(s => new JsonSafeText(s)).ToArbitrary();
}

/// <summary>
/// The settings store's FsCheck properties (experiment 12, #237): round-trip identity per
/// head, clean failure on hostile input, forward compatibility with the previous schema,
/// and the caller-value shape boundary. These graduate to the permanent store contract if
/// the experiment resolves yes. The stores' own paths exercise the source-generated context;
/// the context-free properties mirror it with the same test-side SnakeCase options the
/// schema-version pins already use.
/// </summary>
[Properties(Arbitrary = new[] { typeof(PlayerSettingsArbitrary), typeof(JsonSafeTextArbitrary) }, MaxTest = 200, QuietOnSuccess = true)]
public class PlayerSettingsProperties
{
    private static readonly JsonSerializerOptions SnakeCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private sealed class TempRoot : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), "duack-settings-properties-" + Guid.NewGuid().ToString("N"));

        public TempRoot() => Directory.CreateDirectory(Path);

        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); }
            catch { /* leftover temp dir is not worth failing a property over */ }
        }
    }

    private sealed class MemoryStorage : IKeyValueStorage
    {
        private readonly Dictionary<string, string> _map = new();
        public string? Get(string key) => _map.TryGetValue(key, out var v) ? v : null;
        public bool Set(string key, string value) { _map[key] = value; return true; }
        public void Remove(string key) => _map.Remove(key);
    }

    private static void AssertRoundTrips(PlayerAudioSettings written, PlayerAudioSettings read)
    {
        Assert.Equal(written.SchemaVersion, read.SchemaVersion);
        Assert.Equal(written.MasterVolume, read.MasterVolume);
        Assert.Equal(written.MusicMasterVolume, read.MusicMasterVolume);
        Assert.Equal(written.SfxMasterVolume, read.SfxMasterVolume);
        Assert.Equal(written.CrossfadeSeconds, read.CrossfadeSeconds);

        if (written.CallerValues is null || written.CallerValues.Count == 0)
        {
            Assert.True(read.CallerValues is null || read.CallerValues.Count == 0);
            return;
        }

        Assert.NotNull(read.CallerValues);
        Assert.Equal(written.CallerValues.Count, read.CallerValues!.Count);
        foreach (var (key, value) in written.CallerValues)
        {
            Assert.True(read.CallerValues.TryGetValue(key, out var readBack), $"key '{key}' lost");
            Assert.True(JsonElement.DeepEquals(value, readBack), $"value for '{key}' changed shape");
        }
    }

    // P1. Round-trip identity through the serialization shape (the store heads below run the
    // source-generated context; this mirrors it context-free, as the schema-version pins do).
    [Property]
    public void Round_trip_identity_through_the_settings_shape(PlayerAudioSettings store)
    {
        var json = JsonSerializer.Serialize(store, SnakeCase);
        var read = JsonSerializer.Deserialize<PlayerAudioSettings>(json, SnakeCase);

        Assert.NotNull(read);
        AssertRoundTrips(store, read!);
    }

    // P2. Round-trip identity per head: the desktop file store (through the source-generated
    // context, on real files).
    [Property(MaxTest = 100)]
    public void Round_trip_identity_through_the_desktop_file_store(PlayerAudioSettings store)
    {
        using var root = new TempRoot();
        var fileStore = new FilePlayerSettingsStore(root.Path);

        Assert.True(fileStore.Save(store));
        Assert.True(fileStore.TryLoad(out var read));
        AssertRoundTrips(store, read!);
    }

    // P2. Round-trip identity per head: the web store over a localStorage-shaped KV storage
    // (through the source-generated context, through real JSON strings).
    [Property]
    public void Round_trip_identity_through_the_web_kv_store(PlayerAudioSettings store)
    {
        var webStore = new WebPlayerSettingsStore(new MemoryStorage());

        Assert.True(webStore.Save(store));
        Assert.True(webStore.TryLoad(out var read));
        AssertRoundTrips(store, read!);
    }

    // P3. Clean failure on hostile input: truncations of a real serialization (a half-written
    // file), appended garbage, empties, random strings, a well-formed-but-empty object - both
    // heads report failure-or-clean-store and never throw, whatever the bytes say.
    [Property(MaxTest = 100)]
    public void Hostile_serialized_input_never_throws_on_either_head(
        PlayerAudioSettings store, int cut, int shape, string noise)
    {
        var json = JsonSerializer.Serialize(store, SnakeCase);
        var hostile = shape % 5 switch
        {
            0 => json[..Math.Min(Math.Abs(cut) % (json.Length + 1), json.Length)],
            1 => json + noise,
            2 => "",
            3 => noise,
            _ => "{}",
        };

        using var root = new TempRoot();
        var path = System.IO.Path.Combine(root.Path, FilePlayerSettingsStore.FileName);
        File.WriteAllText(path, hostile);

        var fileStore = new FilePlayerSettingsStore(root.Path);
        var fileVerdict = fileStore.TryLoad(out var fromFile);
        Assert.True(!fileVerdict || fromFile is not null);

        var storage = new MemoryStorage();
        storage.Set(WebPlayerSettingsStore.DefaultKey, hostile);
        var webStore = new WebPlayerSettingsStore(storage);
        var webVerdict = webStore.TryLoad(out var fromWeb);
        Assert.True(!webVerdict || fromWeb is not null);
    }

    // P4. Forward compatibility: the previous schema's shape (no caller values) loads clean,
    // the audio pair survives, and unknown top-level keys are ignored.
    [Property]
    public void A_previous_schema_file_loads_clean_and_keeps_the_audio_pair(PlayerAudioSettings store)
    {
        var legacy = $$"""
            {
              "schema_version": {{store.SchemaVersion}},
              "master_volume": {{store.MasterVolume}},
              "music_master_volume": {{store.MusicMasterVolume}},
              "sfx_master_volume": {{store.SfxMasterVolume}},
              "crossfade_seconds": {{store.CrossfadeSeconds}},
              "a_future_key_this_reader_did_not_know": { "nested": [1, 2, 3] }
            }
            """;

        var read = JsonSerializer.Deserialize<PlayerAudioSettings>(legacy, SnakeCase);

        Assert.NotNull(read);
        Assert.Null(read!.CallerValues);
        Assert.Equal(store.SchemaVersion, read.SchemaVersion);
        Assert.Equal(store.MasterVolume, read.MasterVolume);
        Assert.Equal(store.MusicMasterVolume, read.MusicMasterVolume);
        Assert.Equal(store.SfxMasterVolume, read.SfxMasterVolume);
        Assert.Equal(store.CrossfadeSeconds, read.CrossfadeSeconds);
    }

    // P5. Key and value shape boundaries: the shapes a caller can write round-trip unchanged,
    // including unicode keys, an empty-string key, boundary integers, nulls, and empties.
    [Property]
    public void Caller_value_shapes_round_trip(JsonSafeText unicodeKey, JsonSafeText text, long bigInt)
    {
        var store = new PlayerAudioSettings
        {
            CallerValues = new Dictionary<string, JsonElement>
            {
                [unicodeKey.Value] = JsonSerializer.SerializeToElement<JsonNode?>(text.Value),
                [""] = JsonSerializer.SerializeToElement<JsonNode?>(bigInt),
                ["boundary_long"] = JsonSerializer.SerializeToElement<JsonNode?>(long.MaxValue),
                ["toggle"] = JsonSerializer.SerializeToElement<JsonNode?>(true),
                ["null_value"] = JsonSerializer.SerializeToElement<JsonNode?>(null),
                ["nested"] = JsonSerializer.SerializeToElement<JsonNode?>(
                    new JsonObject { ["deep"] = new JsonArray(1, "two", true, null) }),
                ["empty_object"] = JsonSerializer.SerializeToElement<JsonNode?>(new JsonObject()),
                ["empty_array"] = JsonSerializer.SerializeToElement<JsonNode?>(new JsonArray()),
            },
        };

        var json = JsonSerializer.Serialize(store, SnakeCase);
        var read = JsonSerializer.Deserialize<PlayerAudioSettings>(json, SnakeCase);

        Assert.NotNull(read);
        Assert.NotNull(read!.CallerValues);
        Assert.Equal(store.CallerValues.Count, read.CallerValues!.Count);
        foreach (var (key, value) in store.CallerValues)
        {
            Assert.True(read.CallerValues.TryGetValue(key, out var readBack), $"key '{key}' lost");
            Assert.True(JsonElement.DeepEquals(value, readBack), $"value for '{key}' changed shape");
        }
    }

    // P5b. Reserved-key precedence: a caller entry literally named like an audio property
    // stays in its own table and never shadows the audio pair.
    [Property]
    public void Caller_keys_never_override_the_audio_pair(PlayerAudioSettings store)
    {
        store.CallerValues ??= new Dictionary<string, JsonElement>();
        store.CallerValues["master_volume"] = JsonSerializer.SerializeToElement<JsonNode?>(0.123f);

        var read = JsonSerializer.Deserialize<PlayerAudioSettings>(
            JsonSerializer.Serialize(store, SnakeCase), SnakeCase);

        Assert.NotNull(read);
        Assert.Equal(store.MasterVolume, read!.MasterVolume);
        Assert.True(read.CallerValues!.TryGetValue("master_volume", out var readBack));
        Assert.True(JsonElement.DeepEquals(
            JsonSerializer.SerializeToElement<JsonNode?>(0.123f), readBack));
    }
}
