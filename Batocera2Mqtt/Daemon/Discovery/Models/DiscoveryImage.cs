namespace Batocera2Mqtt.Daemon.Discovery.Models;

/// <summary>
/// Discovery payload for a Home Assistant image entity.
/// </summary>
public record class DiscoveryImage : DiscoveryBase, IDiscovery
{
  /// <summary>
  /// Component type for use in DiscoveryBase.
  /// </summary>
  public static string Component => "image";

  /// <summary>
  /// MQTT topic to listen to for image data.
  /// </summary>
  public required string ImageTopic { get; init; }

  /// <summary>
  /// Use <c>mdi:image</c> for icon.
  /// </summary>
  public new string? Icon { get; init; } = "mdi:image";
}
