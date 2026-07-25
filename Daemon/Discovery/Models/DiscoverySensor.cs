using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon.Discovery.Models;

/// <summary>
/// Discovery payload for a Home Assistant sensor.
/// </summary>
public record class DiscoverySensor : DiscoveryBase, IDiscovery
{
  /// <summary>
  /// Component type for use in DiscoveryBase.
  /// </summary>
  public static string Component => "sensor";

  /// <summary>
  /// MQTT topic to listen to for state updates (includes attributes).
  /// </summary>
  public string? StateTopic { get; init; }

  /// <summary>
  /// Home Assistant device class.
  /// </summary>
  public string? DeviceClass { get; init; }

  /// <summary>
  /// Unit of measurement to report to Home Assistant.
  /// </summary>
  public string? UnitOfMeasurement { get; init; }

  /// <summary>
  /// MQTT topic where availability changes are reported.
  /// </summary>
  public string? AvailabilityTopic { get; init; }

  /// <summary>
  /// Template for formatting state value read from MQTT payload.
  /// </summary>
  public string? ValueTemplate { get; init; }

  /// <summary>
  /// MQTT topic to listen for JSON-formatted attributes.
  /// </summary>
  public string? JsonAttributesTopic { get; init; }

  /// <summary>
  /// Template for formatting attributes read from MQTT payload.
  /// </summary>
  public string? JsonAttributesTemplate { get; init; }
}
