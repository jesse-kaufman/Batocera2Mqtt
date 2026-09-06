namespace Batocera2Mqtt.Common.Models;

/// <summary>
/// Device block embedded in every discovery payload, tying the entities together
/// as one device in Home Assistant. Property names must match Home Assistant's
/// device schema exactly; unknown keys cause discovery to be rejected.
/// </summary>
public sealed record DeviceInfo
{
  public DeviceInfo(string deviceId, string name)
  {
    Identifiers = [deviceId];
    Name = name;
  }

  /// <summary>
  /// Identifiers Home Assistant uses to recognize this device. A single id is
  /// enough, but the schema requires a list.
  /// </summary>
  public IReadOnlyList<string> Identifiers { get; }

  /// <summary>
  /// Device name shown in Home Assistant.
  /// </summary>
  public string Name { get; }

  public string Manufacturer { get; } = "batocera2mqtt";

  public string Model { get; } = "Gaming System";

  public string SwVersion { get; } = "2026.9.0";
}
