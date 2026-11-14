using System.Text.Json;
using Batocera2Mqtt.Daemon.Host;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;

namespace Batocera2Mqtt.Features.SystemStats;

/// <summary>
/// Polls system stats and publishes them on the stats topic when they change.
/// </summary>
/// <param name="reader">Stats reader.</param>
/// <param name="hostInfo">Static host info.</param>
/// <param name="mqtt">MQTT connection.</param>
/// <param name="deviceIdentity">Device identity, for the stats topic.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class SystemStatsWorker(
  SystemStatsReader reader,
  HostInfo hostInfo,
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  ILogger<SystemStatsWorker> logger
) : BackgroundService
{
  /// <summary>
  /// How often stats are read.
  /// </summary>
  private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);

  /// <inheritdoc />
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    // Prime the CPU counters so the first publish includes CPU load.
    reader.Read(hostInfo.Values);

    string? lastPayload = null;
    using var timer = new PeriodicTimer(Interval);

    do
    {
      try
      {
        var payload = JsonSerializer.Serialize(
          reader.Read(hostInfo.Values),
          SystemStatsJsonContext.Default.SystemStatsPayload
        );

        // Rounded values often repeat; skip publishing when nothing changed.
        if (payload != lastPayload)
        {
          await mqtt.PublishAsync(deviceIdentity.StatsTopic, payload, stoppingToken, retain: true);
          lastPayload = payload;
        }
      }
      catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
      {
        return;
      }
      catch (Exception ex)
      {
        LogPublishFailed(ex);
      }
    } while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish system stats")]
  private partial void LogPublishFailed(Exception exception);
}
