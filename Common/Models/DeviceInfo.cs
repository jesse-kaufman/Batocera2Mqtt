namespace Batocera2Mqtt.Common.Models;

public sealed record DeviceInfo(string Id, string Name)
{
  public string Manufacturer { get; } = "batocera2mqtt";
  public string Model { get; } = "Batocera";
  public string SwVersion { get; } = "0.1.0";
  public string DeviceId { get; } = Id;
  public string DeviceName { get; } = Name;
}
