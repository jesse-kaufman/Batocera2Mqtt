using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStationApi.Converters;

/// <summary>
/// JSON converter for parsing dates from API into nullable <c><see cref="DateTime"/></c>.
/// </summary>
public sealed class ApiDateConverter : JsonConverter<DateTime?>
{
  /// <inheritdoc />
  public override DateTime? Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  )
  {
    var s = reader.GetString();
    return DateTime.TryParseExact(
      s,
      "yyyyMMdd'T'HHmmss",
      CultureInfo.InvariantCulture,
      DateTimeStyles.None,
      out var d
    )
      ? d
      : null;
  }

  /// <inheritdoc />
  public override void Write(
    Utf8JsonWriter writer,
    DateTime? value,
    JsonSerializerOptions options
  ) => writer.WriteStringValue(value?.ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
}
