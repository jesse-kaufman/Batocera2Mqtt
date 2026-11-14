using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStation.Converters;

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
  ) =>
    Uri.TryCreate(reader.GetString(), UriKind.Relative, out var uri) ? uri : null;

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, Uri? value, JsonSerializerOptions options) =>
    writer.WriteStringValue(value?.ToString());
}
