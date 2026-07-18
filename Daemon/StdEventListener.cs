// Daemon/StdinEventListener.cs
using Batocera2Mqtt.Common.Events;

namespace Batocera2Mqtt.Daemon;

public sealed class StdinEventListener(
  EventDispatcher dispatcher,
  ILogger<StdinEventListener> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    logger.LogInformation("Stdin listener ready — format: <event-name> [args...]");

    while (!ct.IsCancellationRequested)
    {
      var line = await Console.In.ReadLineAsync(ct);
      if (line is null)
        break; // stdin closed (EOF)
      if (string.IsNullOrWhiteSpace(line))
        continue;

      var parts = line.Split(
        '|',
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
      );

      await dispatcher.DispatchAsync(parts[0], parts[1..], ct);
    }
  }
}
