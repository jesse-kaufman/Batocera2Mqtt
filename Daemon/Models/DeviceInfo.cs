namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// Device block embedded in every discovery payload, tying the entities together
/// as one device in Home Assistant. Property names must match Home Assistant's
/// device schema exactly; unknown keys cause discovery to be rejected.
/// </summary>
public sealed record DeviceInfo
{
  /// <summary>
  /// Identifiers Home Assistant uses to recognize this device. A single id is
  /// enough, but the schema requires a list.
  /// </summary>
  public IReadOnlyList<string> Identifiers { get; }

  /// <summary>
  /// Device name shown in Home Assistant.
  /// </summary>
  public string Name { get; }

  public string Manufacturer { get; } = "Batocera";

  public string Model { get; } = "Gaming System";

  public string SwVersion { get; } = "2026.9.0";

  public string HwVersion { get; }

  public DeviceInfo(string deviceId, string name)
  {
    Identifiers = [deviceId];
    Name = name;
    HwVersion = ReadOsVersion();
  }

  /// <summary>
  /// Reads the <c>VERSION=</c> line from <c>/etc/os-release</c> (the Batocera version).
  /// </summary>
  /// <returns>The OS version, or "unknown" if it could not be determined.</returns>
  private static string ReadOsVersion()
  {
    const string path = "/etc/os-release";

    try
    {
      foreach (var line in File.ReadLines(path))
      {
        if (line.StartsWith("PRETTY_NAME=", StringComparison.Ordinal))
          return line["PRETTY_NAME=".Length..].Trim('"', ' ');
      }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return "unknown";
    }

    return "unknown";
  }
}
