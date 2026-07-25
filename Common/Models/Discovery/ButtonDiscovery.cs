using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Common.Models.Discovery;

public record class ButtonDiscovery : DiscoveryBase, IDiscovery
{
  public static string Component => "button";
  public required string CommandTopic { get; init; }
  public required string PayloadPress { get; init; }
}
