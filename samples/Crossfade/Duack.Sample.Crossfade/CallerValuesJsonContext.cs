using System.Text.Json.Serialization;

namespace Duack.Sample.Crossfade;

/// <summary>
/// Source-generated serialization metadata for the caller values this sample persists
/// (a bool toggle, an int preset index, a float seconds value). The reflection-based
/// <see cref="System.Text.Json.JsonSerializer.SerializeToElement{TValue}(TValue)"/> carries
/// <c>RequiresUnreferencedCode</c>, and MonoGame.Web publish trims by default, so the
/// reflection path is exactly what trimming can break - these primitive
/// <see cref="JsonSerializerContext"/> entries keep the calls statically analyzable.
/// The audio pair itself rides <c>PlayerAudioSettingsJsonContext</c> in the library; only
/// the caller table needed its own metadata.
/// </summary>
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(float))]
internal partial class CallerValuesJsonContext : JsonSerializerContext;
