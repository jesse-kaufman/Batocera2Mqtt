using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common.Models;

public record class DiscoveryButton : DiscoveryBase, IDiscovery
{
  public static string Component => "button";
  public required string CommandTopic { get; init; }
  public required string PayloadPress { get; init; }
}
