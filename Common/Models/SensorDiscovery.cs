using Batocera2Mqtt.Common.Models;

public sealed record SensorDiscovery(
  string Name,
  string UniqueId,
  string StateTopic,
  DeviceInfo Device,
  string? Icon = null, // "mdi:controller"
  string? DeviceClass = null, // for sensors with units (temperature, etc.)
  string? UnitOfMeasurement = null,
  string? AvailabilityTopic = null
);
