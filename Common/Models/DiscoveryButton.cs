using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common.Models;

/// <summary>
/// Discovery payload for a button in Home Assistant.
/// </summary>
public record class DiscoveryButton : DiscoveryBase, IDiscovery
{
  /// <summary>
  /// Component type for use in DiscoveryBase.
  /// </summary>
  public static string Component => "button";

  /// <summary>
  /// Command topic for button to receive events on.
  /// </summary>
  public required string CommandTopic { get; init; }

  /// <summary>
  /// Payload to send when button is pressed.
  /// </summary>
  public required string PayloadPress { get; init; }
}
