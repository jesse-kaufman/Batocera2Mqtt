using System.Text.Json;
using Batocera2Mqtt.Daemon.Mqtt;

namespace Batocera2Mqtt.Daemon.State;

/// <summary>
/// Publishes device state changes to MQTT as they occur, and current state after reconnecting.
/// </summary>
/// <param name="device">Device holding current state.</param>
/// <param name="publisher">Publisher for state payloads.</param>
/// <param name="mqtt">MQTT connection, watched for reconnects.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class StatePublisherWorker(
  Device device,
  StatePublisher publisher,
  MqttConnection mqtt,
  ILogger<StatePublisherWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    mqtt.OnReconnect(ct =>
      publisher.PublishAsync(new DeviceStatePayload(device.State, device.Attributes), ct)
    );

    await foreach (var payload in device.Changes.ReadAllAsync(stoppingToken))
    {
      try
      {
        await publisher.PublishAsync(payload, stoppingToken);
#pragma warning disable CA1873 // Avoid potentially expensive logging
        LogPublishPayload(
          JsonSerializer.Serialize(payload, AppJsonContext.Default.DeviceStatePayload)
        );
#pragma warning restore CA1873 // Avoid potentially expensive logging
      }
      catch (OperationCanceledException)
      {
        break;
      }
      catch (Exception ex)
      {
        LogPublishFailed(ex);
      }
    }
  }

  [LoggerMessage(Level = LogLevel.Error, Message = "Failed to publish device state")]
  private partial void LogPublishFailed(Exception ex);

  [LoggerMessage(Level = LogLevel.Trace, Message = "Sending payload: {Payload}")]
  private partial void LogPublishPayload(string payload);
}
