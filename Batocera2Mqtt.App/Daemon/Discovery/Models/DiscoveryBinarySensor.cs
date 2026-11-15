namespace Batocera2Mqtt.Daemon.Discovery.Models;

/// <summary>
/// Discovery payload for a Home Assistant binary sensor.
/// </summary>
public record class DiscoveryBinarySensor : DiscoveryBase, IDiscovery
{
  /// <summary>
  /// Component type for use in DiscoveryBase.
  /// </summary>
  public static string Component => "binary_sensor";

  /// <summary>
  /// MQTT topic to listen to for state updates.
  /// </summary>
  public required string StateTopic { get; init; }

  /// <summary>
  /// Template that renders <c>ON</c> or <c>OFF</c> from the MQTT payload.
  /// </summary>
  public required string ValueTemplate { get; init; }

  /// <summary>
  /// Home Assistant device class (e.g. <c>running</c>), which sets how the state is shown.
  /// </summary>
  public string? DeviceClass { get; init; }
}
