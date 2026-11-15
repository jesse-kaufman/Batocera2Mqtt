using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon.Discovery.Models;

public record class DiscoveryBase
{
  /// <summary>
  /// Entity name, shown after the device name. Null makes this the device's main
  /// entity, named after the device alone (always serialized, as HA reads an
  /// explicit null differently from a missing name).
  /// </summary>
  [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
  public required string? Name { get; init; }
  public string? UniqueId { get; init; }
  public DeviceInfo? Device { get; init; }
  public string? Icon { get; init; }
  public string? AvailabilityTopic { get; init; }
  public string PayloadAvailable { get; init; } = "online";
  public string PayloadNotAvailable { get; init; } = "offline";
  public bool EnabledByDefault { get; init; } = true;

  /// <summary>
  /// Home Assistant entity category: <c>diagnostic</c>, <c>config</c>, or <c>null</c> for primary.
  /// Sensors cannot use <c>config</c>.
  /// </summary>
  public string? EntityCategory { get; init; }

  /// <summary>
  /// Adds device identity to partial discovery payload.
  /// </summary>
  /// <param name="deviceIdentity">Device identity information for merging.</param>
  /// <param name="entityId">ID of entity being announced.</param>
  /// <returns>Complete discovery payload with device information.</returns>
  public DiscoveryBase WithIdentity(DeviceConfig deviceIdentity, string entityId) =>
    this with
    {
      Device = deviceIdentity.ToDeviceInfo(),
      UniqueId = $"{deviceIdentity.DeviceId}_{entityId}",
      AvailabilityTopic = deviceIdentity.AvailabilityTopic,
    };
}
