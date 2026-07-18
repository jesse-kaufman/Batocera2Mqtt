using System.Text.Json.Serialization;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Common.Json;

[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, // HA discovery keys: state_topic, unique_id
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]
[JsonSerializable(typeof(SensorDiscovery))]
[JsonSerializable(typeof(DeviceInfo))]
[JsonSerializable(typeof(GameAttributes))]
public sealed partial class AppJsonContext : JsonSerializerContext { }
