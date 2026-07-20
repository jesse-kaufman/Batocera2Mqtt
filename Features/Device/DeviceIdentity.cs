using System.Text.RegularExpressions;
using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Features.Device;

public sealed partial class DeviceIdentity(IConfiguration config)
{
  /// <summary>
  /// Device ID from config (default: "batocera") formatted to be safe
  /// for MQTT topic and Home Assistant ID.
  /// </summary>
  public string Id { get; } = FormatDeviceId(config["DeviceId"] ?? "batocera");

  /// <summary>
  /// Home Assistant device name from config (default: "Batocera").
  /// </summary>
  public string Name { get; } = config["DeviceName"] ?? "Batocera";

  /// <summary>
  /// State topic for all sensors in device.
  /// </summary>
  public string StateTopic => $"{Id}/state";

  /// <summary>
  /// Returns an instance of DeviceInfo for MQTT discovery payloads.
  /// </summary>
  /// <returns>Device info for MQTT discovery payloads.</returns>
  public DeviceInfo ToDeviceInfo() => new(Id, Name);

  /// <summary>
  /// Converts device ID into a value safe for MQTT topic and Home Assistant unique ID.
  /// </summary>
  /// <param name="input">Input string.</param>
  /// <returns>Safe device ID string.</returns>
  public static string FormatDeviceId(string input) =>
    NonAlphanumeric().Replace(input.Trim().ToLowerInvariant(), "_").Trim('_');

  [GeneratedRegex("[^a-z0-9]+")]
  private static partial Regex NonAlphanumeric();
}
