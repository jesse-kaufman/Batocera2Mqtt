namespace Batocera2Mqtt.Common.Models;

public sealed record class SensorDiscovery
{
  public required string Name { get; init; }
  public string? StateTopic { get; init; } = "batocera/state";
  public string? UniqueId { get; init; }
  public DeviceInfo? Device { get; init; }
  public string? Icon { get; init; }
  public string? DeviceClass { get; init; }
  public string? UnitOfMeasurement { get; init; }
  public string? AvailabilityTopic { get; init; }
  public string? ValueTemplate { get; init; }
  public string? JsonAttributesTopic { get; init; }
  public string? JsonAttributesTemplate { get; init; }
}
