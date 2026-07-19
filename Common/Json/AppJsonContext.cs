using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.CurrentGame.Models;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Common.Json;

[JsonSourceGenerationOptions(
  PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
  DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
)]
[JsonSerializable(typeof(SensorDiscovery))]
[JsonSerializable(typeof(DeviceInfo))]
[JsonSerializable(typeof(DeviceAttributes))]
[JsonSerializable(typeof(DeviceStatePayload))]
[JsonSerializable(
  typeof(Dictionary<string, GameSystemInfo>),
  TypeInfoPropertyName = "GameSystemsFile"
)]
public sealed partial class AppJsonContext : JsonSerializerContext
{
  public JsonTypeInfo DictionaryStringGameSystemInfo { get; internal set; }
}
