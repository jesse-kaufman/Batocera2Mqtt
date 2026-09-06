namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Resolves a joystick device path (e.g. <c>/dev/input/js0</c>) to its human-readable name.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class ControllerNameResolver(ILogger<ControllerNameResolver> logger)
{
  /// <summary>
  /// Looks up the controller name for a joystick device path via sysfs.
  /// </summary>
  /// <param name="devicePath">Device path, e.g. <c>/dev/input/js0</c>.</param>
  /// <returns>Resolved controller name, or <paramref name="devicePath"/> if it could not be resolved.</returns>
  public string Resolve(string devicePath)
  {
    var deviceName = Path.GetFileName(devicePath);
    var namePath = $"/sys/class/input/{deviceName}/device/name";

    try
    {
      return File.ReadAllText(namePath).Trim() is { Length: > 0 } name ? name : devicePath;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      LogResolveFailed(devicePath, namePath, ex.Message);
      return devicePath;
    }
  }

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Could not resolve controller name for {DevicePath} via {NamePath}: {Error}"
  )]
  private partial void LogResolveFailed(string devicePath, string namePath, string error);
}
