using System.Text.Json.Serialization;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Features.SystemState.Models;

namespace Batocera2Mqtt;

/// <summary>
/// JSON Serializer context for interacting with MQTT/Home Assistant.
/// </summary>
[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  UseStringEnumConverter = true
)]
[JsonSerializable(typeof(DiscoverySensor))]
[JsonSerializable(typeof(DiscoveryButton))]
[JsonSerializable(typeof(DiscoveryImage))]
[JsonSerializable(typeof(DeviceInfo))]
[JsonSerializable(typeof(DeviceAttributes))]
[JsonSerializable(typeof(DeviceStatePayload))]
[JsonSerializable(typeof(Dictionary<string, SystemInfo>), TypeInfoPropertyName = "GameSystemsFile")]
public sealed partial class AppJsonContext : JsonSerializerContext;
