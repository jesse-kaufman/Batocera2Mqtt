namespace Batocera2Mqtt.Features.GameControllers;

/// <summary>
/// Resolves a joystick device path (e.g. <c>/dev/input/js0</c>) to its human-readable name.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class GameControllerNameResolver(ILogger<GameControllerNameResolver> logger)
{
  /// <summary>
  /// Looks up the controller name for a joystick device path.
  /// Prefers the parent USB device's <c>product</c> string (the same source udev uses for
  /// <c>ID_MODEL</c>, and what <c>lsusb</c> shows) since the joystick driver's own name can be
  /// a generic driver-supplied name (e.g. <c>xpad</c> reporting "Generic X-Box pad"). Falls
  /// back to the joystick's own device name, then the device path, if no USB product is found.
  /// </summary>
  /// <param name="devicePath">Device path, e.g. <c>/dev/input/js0</c>.</param>
  /// <returns>Resolved controller name, or <paramref name="devicePath"/> if it could not be resolved.</returns>
  public string Resolve(string devicePath)
  {
    var deviceName = Path.GetFileName(devicePath);
    var sysFsPath = $"/sys/class/input/{deviceName}";

    return TryReadUsbProduct(sysFsPath) ?? TryReadJoystickName(sysFsPath) ?? devicePath;
  }

  /// <summary>
  /// Walks up from the joystick's sysfs directory looking for the parent USB device node
  /// (identified by having a <c>product</c> file) and returns its product string.
  /// </summary>
  /// <param name="sysFsPath">Path to the joystick's sysfs directory, e.g. <c>/sys/class/input/js0</c>.</param>
  private string? TryReadUsbProduct(string sysFsPath)
  {
    try
    {
      var current =
        new DirectoryInfo(sysFsPath).ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo;

      while (current is not null)
      {
        var productPath = Path.Combine(current.FullName, "product");

        if (File.Exists(productPath) && ReadFileTrimmed(productPath) is { Length: > 0 } product)
          return product;

        current = current.Parent;
      }
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      LogUsbLookupFailed(sysFsPath, ex.Message);
    }

    return null;
  }

  /// <summary>
  /// Reads the joystick device's own name from sysfs, as reported by its kernel input driver.
  /// </summary>
  /// <param name="sysFsPath">Path to the joystick's sysfs directory, e.g. <c>/sys/class/input/js0</c>.</param>
  private string? TryReadJoystickName(string sysFsPath)
  {
    var namePath = Path.Combine(sysFsPath, "device", "name");

    try
    {
      return ReadFileTrimmed(namePath);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      LogNameLookupFailed(namePath, ex.Message);
      return null;
    }
  }

  private static string? ReadFileTrimmed(string path) =>
    File.ReadAllText(path).Trim() is { Length: > 0 } text ? text : null;

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Could not walk sysfs USB device tree from {SysFsPath}: {Error}"
  )]
  private partial void LogUsbLookupFailed(string sysFsPath, string error);

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Could not resolve controller name from {NamePath}: {Error}"
  )]
  private partial void LogNameLookupFailed(string namePath, string error);
}
