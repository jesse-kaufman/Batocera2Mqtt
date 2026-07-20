using System.Text.RegularExpressions;
using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Features.Device;

public sealed partial class DeviceIdentity(IConfiguration config)
{
  public string Id { get; } = FormatDeviceId(config["DeviceId"] ?? "batocera");
  public string Name { get; } = config["DeviceName"] ?? "Batocera";
  public string StateTopic => $"{Id}/state";

  public DeviceInfo ToDeviceInfo() => new(Id, Name);

  public static string FormatDeviceId(string input) =>
    NonAlphanumeric().Replace(input.Trim().ToLowerInvariant(), "_").Trim('_');

  [GeneratedRegex("[^a-z0-9]+")]
  private static partial Regex NonAlphanumeric();
}
