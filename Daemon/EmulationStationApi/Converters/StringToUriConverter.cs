using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStationApi.Converters;

/// <summary>
/// JSON converter for converting a string to relative <see cref="Uri"/> when reading from API.
/// </summary>
public sealed class StringToUriConverter : JsonConverter<Uri?>
{
  /// <inheritdoc />
  public override Uri? Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  ) => reader.GetString() is { } str ? new Uri(str) : null;

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, Uri? value, JsonSerializerOptions options) =>
    writer.WriteStringValue(value?.ToString());
}
