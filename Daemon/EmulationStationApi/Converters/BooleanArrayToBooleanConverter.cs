using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStationApi.Converters;

/// <summary>
/// JSON converter to convert boolean array into boolean when reading from API.
/// </summary>
public sealed class BooleanArrayToBooleanConverter : JsonConverter<bool>
{
  /// <inheritdoc />
  public override bool Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  ) =>
    JsonSerializer.Deserialize(ref reader, EmulationStationApiJsonContext.Default.ListBoolean)?[0]
    ?? false;

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
    writer.WriteBooleanValue(!value);
}
