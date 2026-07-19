namespace Batocera2Mqtt.Common.Models;

public sealed record SensorDiscovery(
  string Name,
  string? StateTopic,
  string? UniqueId = null,
  DeviceInfo? Device = null,
  string? Icon = null,
  string? DeviceClass = null,
  string? UnitOfMeasurement = null,
  string? AvailabilityTopic = null,
  string? ValueTemplate = null,
  string? JsonAttributesTopic = null,
  string? JsonAttributesTemplate = null
);
