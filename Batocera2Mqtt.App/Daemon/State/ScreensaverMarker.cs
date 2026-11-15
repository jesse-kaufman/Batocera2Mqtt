namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Remembers whether the screensaver is running across daemon restarts. Kept in
/// /tmp (tmpfs on Batocera) so a reboot clears it, as the screensaver can't
/// survive one.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class ScreensaverMarker(ILogger<ScreensaverMarker> logger)
{
  private readonly string _filePath = "/tmp/batocera2mqtt-screensaver";

  /// <summary>
  /// Whether the screensaver was running when the daemon last recorded it.
  /// </summary>
  public bool Exists => File.Exists(_filePath);

  /// <summary>
  /// Records whether the screensaver is running.
  /// </summary>
  /// <param name="running">True to create the marker, false to remove it.</param>
  public void Set(bool running)
  {
    try
    {
      if (running)
        File.WriteAllText(_filePath, string.Empty);
      else
        File.Delete(_filePath);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      LogWriteFailed(ex, _filePath);
    }
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not update screensaver marker {Path}")]
  private partial void LogWriteFailed(Exception ex, string path);
}
