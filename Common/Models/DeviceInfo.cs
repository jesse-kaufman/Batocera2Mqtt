namespace Batocera2Mqtt.Common.Models;

public sealed record DeviceInfo(string[] Identifiers, string Name)
{
  public string Manufacturer { get; } = "batocera2mqtt";
  public string Model { get; } = "Batocera";
  public string SwVersion { get; } = "0.1.0";

  public static DeviceInfo Default { get; } = new(["batocera"], "Batocera");
}
