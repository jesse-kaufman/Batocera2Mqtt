using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.SystemStats;

/// <summary>
/// System stats entities: temperatures, CPU load, memory, data partition space,
/// and host info. Stats are published by <see cref="SystemStatsWorker"/>; host
/// info is the <c>host</c> attribute on the main sensor.
/// </summary>
/// <param name="deviceIdentity">Device identity, for the stats topic.</param>
/// <param name="reader">Stats reader, for the temperature sensors found at startup.</param>
public sealed class SystemStatsFeature(DeviceConfig deviceIdentity, SystemStatsReader reader)
  : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // Temperatures (one sensor per hwmon reading found)
    //
    .. reader.TemperatureSensors.Select(t =>
      Entity.Create(
        $"temperature_{t.Key}",
        new DiscoverySensor
        {
          Name = t.Name,
          EntityCategory = "diagnostic",
          StateTopic = deviceIdentity.StatsTopic,
          ValueTemplate = $"{{{{ value_json.temperatures.{t.Key} }}}}",
          DeviceClass = "temperature",
          UnitOfMeasurement = "°C",
          StateClass = "measurement",
          EnabledByDefault = t.EnabledByDefault,
        }
      )
    ),
    //
    // CPU load (sensor)
    //
    Entity.Create(
      "cpu_load",
      new DiscoverySensor
      {
        Name = "CPU load",
        EntityCategory = "diagnostic",
        Icon = "mdi:cpu-64-bit",
        StateTopic = deviceIdentity.StatsTopic,
        ValueTemplate = "{{ value_json.cpu_load }}",
        UnitOfMeasurement = "%",
        StateClass = "measurement",
        SuggestedDisplayPrecision = 1,
      }
    ),
    //
    // Load average (sensor; 5 and 15 minute values as attributes)
    //
    Entity.Create(
      "load_average",
      new DiscoverySensor
      {
        Name = "Load average",
        EntityCategory = "diagnostic",
        Icon = "mdi:gauge",
        StateTopic = deviceIdentity.StatsTopic,
        ValueTemplate = "{{ value_json.load_1 }}",
        StateClass = "measurement",
        SuggestedDisplayPrecision = 2,
        JsonAttributesTopic = deviceIdentity.StatsTopic,
        JsonAttributesTemplate =
          "{{ {'load_5': value_json.load_5, 'load_15': value_json.load_15} | tojson }}",
      }
    ),
    //
    // Memory used (sensor)
    //
    Entity.Create(
      "memory_used",
      new DiscoverySensor
      {
        Name = "Memory used",
        EntityCategory = "diagnostic",
        Icon = "mdi:memory",
        StateTopic = deviceIdentity.StatsTopic,
        ValueTemplate = "{{ value_json.memory_used_percent }}",
        UnitOfMeasurement = "%",
        StateClass = "measurement",
        SuggestedDisplayPrecision = 1,
        JsonAttributesTopic = deviceIdentity.StatsTopic,
        JsonAttributesTemplate =
          "{{ {'available_mb': value_json.memory_available_mb, 'total_mb': value_json.memory_total_mb} | tojson }}",
      }
    ),
    //
    // Data partition free space (sensor)
    //
    Entity.Create(
      "data_free_space",
      new DiscoverySensor
      {
        Name = "Data partition free space",
        EntityCategory = "diagnostic",
        Icon = "mdi:harddisk",
        StateTopic = deviceIdentity.StatsTopic,
        ValueTemplate = "{{ value_json.disk_free_gib }}",
        DeviceClass = "data_size",
        UnitOfMeasurement = "GiB",
        StateClass = "measurement",
        SuggestedDisplayPrecision = 1,
        JsonAttributesTopic = deviceIdentity.StatsTopic,
        JsonAttributesTemplate =
          "{{ {'total_gib': value_json.disk_total_gib, 'used_percent': value_json.disk_used_percent} | tojson }}",
      }
    ),
    //
    // Host info (diagnostic sensor; batocera-info details as attributes)
    //
    Entity.Create(
      "host",
      new DiscoverySensor
      {
        Name = "Host",
        Icon = "mdi:information-outline",
        EntityCategory = "diagnostic",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.host.info.model | default('unknown') }}",
        JsonAttributesTopic = deviceIdentity.StateTopic,
        JsonAttributesTemplate = "{{ value_json.attributes.host | tojson }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) => Task.CompletedTask;
}
