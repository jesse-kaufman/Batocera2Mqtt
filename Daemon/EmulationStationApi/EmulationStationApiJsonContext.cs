using System.Text.Json;
using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon.EmulationStationApi.Models;

namespace Batocera2Mqtt.Daemon.EmulationStationApi;

/// <summary>
/// JSON Serializer context for interacting with Batocera API.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Game))]
[JsonSerializable(typeof(GameSystem))]
[JsonSerializable(typeof(MediaFile))]
[JsonSerializable(typeof(List<bool>))]
public sealed partial class EmulationStationApiJsonContext : JsonSerializerContext;
