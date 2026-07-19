namespace Batocera2Mqtt.Common.Models;

public sealed record DeviceInfo(string[] Identifiers, string Name)
{
  public static string Manufacturer => "batocera2mqtt";
  public static string Model => "Batocera";
  public static string SwVersion => "0.1.0";

  public static DeviceInfo Default { get; } = new(["batocera"], "Batocera");
}
