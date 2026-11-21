using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Publishes screenshots of the running game: the first shortly after the game
/// starts (past its loading screen), then every <see cref="AppOptions.ScreenshotInterval"/>
/// seconds while playing. Puts the default image back when the game ends.
/// </summary>
/// <param name="device">Device state, watched for games starting and ending.</param>
/// <param name="capture">Screen capturer.</param>
/// <param name="images">Image publisher.</param>
/// <param name="options">App options holding the screenshot interval.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ScreenshotWorker(
  Device device,
  ScreenCapture capture,
  ImagePublisher images,
  AppOptions options,
  ILogger<ScreenshotWorker> logger
) : BackgroundService
{
  /// <summary>
  /// How often device state is checked for a game starting or ending.
  /// </summary>
  private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

  /// <summary>
  /// How long after a game starts before the first screenshot, to skip loading screens.
  /// </summary>
  private static readonly TimeSpan FirstScreenshotDelay = TimeSpan.FromSeconds(30);

  /// <inheritdoc />
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    if (options.ScreenshotInterval <= 0)
      return;

    var interval = TimeSpan.FromSeconds(options.ScreenshotInterval);

    // Start of the game being captured, so a new game restarts the first-shot delay.
    DateTime? gameStart = null;
    var nextScreenshot = DateTime.MinValue;
    // True at startup so a screenshot retained from a previous run is replaced.
    var showingScreenshot = true;

    using var timer = new PeriodicTimer(PollInterval);

    while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
    {
      try
      {
        if (device.State != DeviceState.Playing)
        {
          gameStart = null;
          if (showingScreenshot)
          {
            await images.PublishScreenshotAsync(null, stoppingToken);
            showingScreenshot = false;
          }
          continue;
        }

        var now = DateTime.UtcNow;
        var lastGameStart = device.Attributes.LastGameStart;
        if (lastGameStart != gameStart)
        {
          gameStart = lastGameStart;
          nextScreenshot = now + FirstScreenshotDelay;
        }

        if (now < nextScreenshot)
          continue;

        nextScreenshot = now + interval;
        if (await capture.CaptureAsync(stoppingToken) is { } screenshot)
        {
          await images.PublishScreenshotAsync(screenshot, stoppingToken);
          showingScreenshot = true;
        }
      }
      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        return;
      }
      catch (Exception ex)
      {
        LogScreenshotFailed(ex);
      }
    }
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish screenshot")]
  private partial void LogScreenshotFailed(Exception exception);
}
