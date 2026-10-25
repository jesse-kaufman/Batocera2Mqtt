using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStationApi.Converters;

/// <summary>
/// JSON converter to flip boolean state when reading from API.
/// </summary>
public sealed class FlipBooleanConverter : JsonConverter<bool>
{
  /// <inheritdoc />
  public override bool Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  ) => !reader.GetBoolean();

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
    writer.WriteBooleanValue(!value);
}
