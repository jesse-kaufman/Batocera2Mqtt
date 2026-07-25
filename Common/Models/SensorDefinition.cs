using Batocera2Mqtt.Common.Models.Discovery;

namespace Batocera2Mqtt.Common.Models;

/// <summary>
/// Sensor definition containing sensor ID and discovery configuration.
/// </summary>
/// <param name="Id">Sensor ID.</param>
/// <param name="Discovery">Sensor discovery configuration.</param>
public sealed record SensorDefinition(string Id, SensorDiscovery Discovery);
