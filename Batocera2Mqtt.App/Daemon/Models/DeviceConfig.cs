using System.Text.RegularExpressions;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Host;

namespace Batocera2Mqtt.Daemon.Models;

public sealed partial class DeviceConfig(DiscoveryOptions options, HostInfo hostInfo)
{
  /// <summary>
  /// Device ID from options (default: "batocera") formatted to be safe
  /// for MQTT topic and Home Assistant ID.
  /// </summary>
  public string DeviceId { get; } = FormatDeviceId(options.DeviceId);

  /// <summary>
  /// Home Assistant device name from options (default: "Batocera").
  /// </summary>
  public string Name { get; } = options.DeviceName;

  /// <summary>
  /// Base MQTT topic for device.
  /// </summary>
  public string BaseTopic => $"batocera2mqtt-v3/{DeviceId}";

  /// <summary>
  /// State topic for all sensors in device.
  /// </summary>
  public string StateTopic => $"{BaseTopic}/state";

  /// <summary>
  /// Command topic for all sensors in device.
  /// </summary>
  public string CommandTopic => $"{BaseTopic}/command";

  /// <summary>
  /// Availability topic for device.
  /// </summary>
  public string AvailabilityTopic => $"{BaseTopic}/availability";

  /// <summary>
  /// Topic carrying cover art for the running game.
  /// </summary>
  public string CurrentGameImageTopic => $"{BaseTopic}/image/current-game";

  /// <summary>
  /// Topic carrying cover art for the selected game (also the running game while playing).
  /// </summary>
  public string SelectedGameImageTopic => $"{BaseTopic}/image/selected-game";

  /// <summary>
  /// Topic carrying logo for the currently-selected platform.
  /// </summary>
  public string SelectedPlatformLogoTopic => $"{BaseTopic}/image/selected-platform";

  /// <summary>
  /// Topic carrying cover art for the game shown by the screensaver.
  /// </summary>
  public string ScreensaverGameImageTopic => $"{BaseTopic}/image/screensaver-game";

  /// <summary>
  /// Topic carrying logo for the platform of the game shown by the screensaver.
  /// </summary>
  public string ScreensaverPlatformLogoTopic => $"{BaseTopic}/image/screensaver-platform";

  /// <summary>
  /// Topic carrying the backdrop (fan art, screenshot or title screen) for the game
  /// being shown: the running game, the selected game, or the screensaver's game.
  /// </summary>
  public string GameBackdropTopic => $"{BaseTopic}/image/game-backdrop";

  /// <summary>
  /// Topic carrying the latest screenshot of the running game.
  /// </summary>
  public string ScreenshotImageTopic => $"{BaseTopic}/image/screenshot";

  /// <summary>
  /// Topic carrying host stats (temperatures, memory, disk, CPU load).
  /// </summary>
  public string StatsTopic => $"{BaseTopic}/stats";

  /// <summary>
  /// Returns an instance of DeviceInfo for MQTT discovery payloads.
  /// </summary>
  /// <returns>Device info for MQTT discovery payloads.</returns>
  public DeviceInfo ToDeviceInfo() =>
    new(
      DeviceId,
      Name,
      options.WebApiPort,
      hostInfo.Model ?? hostInfo.OsName ?? "unknown",
      hostInfo.OsVersion ?? "unknown"
    );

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
