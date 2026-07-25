using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common.Models.Discovery;

public record class SensorDiscovery : DiscoveryBase, IDiscovery
{
  public static string Component => "sensor";
  public string? DeviceClass { get; init; }
  public string? UnitOfMeasurement { get; init; }
  public string? AvailabilityTopic { get; init; }
  public string? ValueTemplate { get; init; }
  public string? JsonAttributesTopic { get; init; }
  public string? JsonAttributesTemplate { get; init; }
}
