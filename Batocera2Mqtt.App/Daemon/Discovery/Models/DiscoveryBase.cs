using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Daemon.Discovery.Models;

public record class DiscoveryBase
{
  public required string Name { get; init; }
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
