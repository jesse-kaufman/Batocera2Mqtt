using System.Text.Json;
using System.Text.Json.Serialization;

namespace Batocera2Mqtt.Daemon.EmulationStation.Converters;

/// <summary>
/// JSON converter for booleans sent by the API as strings (<c>"true"</c>/<c>"false"</c>).
/// Also accepts real JSON booleans.
/// </summary>
public sealed class StringBooleanConverter : JsonConverter<bool>
{
  /// <summary>
  /// Reads a boolean from either a JSON boolean or a string token.
  /// </summary>
  /// <param name="reader">JSON reader positioned at the value.</param>
  /// <returns>Parsed boolean value.</returns>
  /// <exception cref="JsonException">Value is not a boolean or boolean string.</exception>
  public static bool ReadBoolean(ref Utf8JsonReader reader) =>
    reader.TokenType switch
    {
      JsonTokenType.True => true,
      JsonTokenType.False => false,
      JsonTokenType.String when bool.TryParse(reader.GetString(), out var b) => b,
      _ => throw new JsonException($"Cannot convert {reader.TokenType} to boolean."),
    };

  /// <inheritdoc />
  public override bool Read(
    ref Utf8JsonReader reader,
    Type typeToConvert,
    JsonSerializerOptions options
  ) => ReadBoolean(ref reader);

  /// <inheritdoc />
  public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
    writer.WriteBooleanValue(value);
}
