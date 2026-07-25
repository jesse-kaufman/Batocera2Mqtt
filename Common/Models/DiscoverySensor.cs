using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common.Models;

public record class DiscoverySensor : DiscoveryBase, IDiscovery
{
  public static string Component => "sensor";
  public string? DeviceClass { get; init; }
  public string? UnitOfMeasurement { get; init; }
  public string? AvailabilityTopic { get; init; }
  public string? ValueTemplate { get; init; }
  public string? JsonAttributesTopic { get; init; }
  public string? JsonAttributesTemplate { get; init; }
}
