namespace Batocera2Mqtt.Common.Models;

public sealed record DeviceInfo(
  string[] Identifiers,
  string Name,
  string? Manufacturer = null,
  string? Model = null,
  string? SwVersion = null
)
{
  public static DeviceInfo Default { get; } =
    new(
      Identifiers: ["batocera"],
      Name: "Batocera",
      Manufacturer: "batocera2mqtt",
      Model: "Batocera",
      SwVersion: "0.1.0"
    );
}
