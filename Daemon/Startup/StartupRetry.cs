using Batocera2Mqtt.Daemon.Mqtt;

namespace Batocera2Mqtt.Daemon.Startup;

/// <summary>
/// Retry helper for hosted services whose startup work needs the broker.
/// </summary>
public static partial class StartupRetry
{
  private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(2);
  private static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(60);

  /// <summary>
  /// Runs startup work, retrying with backoff while the broker is unreachable.
  /// A rejected connection (bad credentials, for example) will never succeed on
  /// retry, so it is rethrown to stop the host rather than looping forever.
  /// </summary>
  /// <param name="work">Startup work to attempt.</param>
  /// <param name="description">What is being attempted, for logging.</param>
  /// <param name="logger">Logger instance.</param>
  /// <param name="ct">Cancellation token.</param>
  public static async Task RunAsync(
    Func<CancellationToken, Task> work,
    string description,
    ILogger logger,
    CancellationToken ct
  )
  {
    var delay = InitialDelay;

    while (!ct.IsCancellationRequested)
    {
      try
      {
        await work(ct);
        return;
      }
      catch (OperationCanceledException)
      {
        return;
      }
      catch (MqttConnectionRejectedException)
      {
        // Credentials or client id are wrong; retrying cannot fix it.
        throw;
      }
      catch (Exception ex)
      {
        LogRetrying(logger, ex, description, delay.TotalSeconds);

        try
        {
          await Task.Delay(delay, ct);
        }
        catch (OperationCanceledException)
        {
          return;
        }

        delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, MaxDelay.TotalSeconds));
      }
    }
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "{Description} failed; retrying in {Delay}s")]
  private static partial void LogRetrying(
    ILogger logger,
    Exception exception,
    string description,
    double delay
  );
}
