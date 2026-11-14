using System.Text.Json;
using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon.EmulationStation.Converters;
using Batocera2Mqtt.Daemon.EmulationStation.Models;

namespace Batocera2Mqtt.Daemon.EmulationStation;

/// <summary>
/// JSON Serializer context for interacting with Batocera API.
/// <para>
/// The API sends booleans as strings, so <see cref="StringBooleanConverter"/> is
/// applied to every <c>bool</c> property.
/// </para>
/// </summary>
[JsonSourceGenerationOptions(
  JsonSerializerDefaults.Web,
  UseStringEnumConverter = true,
  Converters = [typeof(StringBooleanConverter)]
)]
[JsonSerializable(typeof(Game))]
[JsonSerializable(typeof(GameSystem))]
[JsonSerializable(typeof(MediaFile))]
public sealed partial class EmulationStationApiJsonContext : JsonSerializerContext;
