using System.Text.Json.Serialization;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Common.Models.Discovery;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Common;

[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
  UseStringEnumConverter = true
)]
[JsonSerializable(typeof(SensorDiscovery))]
[JsonSerializable(typeof(ButtonDiscovery))]
[JsonSerializable(typeof(DeviceInfo))]
[JsonSerializable(typeof(DeviceAttributes))]
[JsonSerializable(typeof(DeviceStatePayload))]
[JsonSerializable(typeof(Dictionary<string, SystemInfo>), TypeInfoPropertyName = "GameSystemsFile")]
public sealed partial class AppJsonContext : JsonSerializerContext { }
