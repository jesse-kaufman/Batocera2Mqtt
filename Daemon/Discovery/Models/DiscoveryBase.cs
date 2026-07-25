using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon.Discovery.Models;

public record class DiscoveryBase
{
  public required string Name { get; init; }
  public string? StateTopic { get; init; }
  public string? UniqueId { get; init; }
  public DeviceInfo? Device { get; init; }
  public string? Icon { get; init; }

  /// <summary>
  /// Adds device identity to partial discovery payload.
  /// </summary>
  /// <param name="deviceIdentity">Device identity information for merging.</param>
  /// <param name="entityId">ID of entity being announced.</param>
  /// <returns>Complete discovery payload with device information.</returns>
  public DiscoveryBase WithIdentity(DeviceIdentity deviceIdentity, string entityId) =>
    this with
    {
      StateTopic = deviceIdentity.StateTopic,
      Device = deviceIdentity.ToDeviceInfo(),
      UniqueId = $"{deviceIdentity.Id}_{entityId}",
    };
}
