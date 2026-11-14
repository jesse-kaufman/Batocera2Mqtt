using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStation.Converters;

/// <summary>
/// JSON converter to flip boolean state when reading from API. Accepts the same
/// string or boolean values as <see cref="StringBooleanConverter"/>.
/// </summary>
public sealed class FlipBooleanConverter : JsonConverter<bool>
{
  /// <inheritdoc />
  public override bool Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  ) => !StringBooleanConverter.ReadBoolean(ref reader);

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
    writer.WriteBooleanValue(!value);
}
