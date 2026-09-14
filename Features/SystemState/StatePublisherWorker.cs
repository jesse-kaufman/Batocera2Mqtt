using System.Text.Json;
using System.Text.Json.Serialization;
using Batocera2Mqtt.Daemon;

namespace Batocera2Mqtt.Features.SystemState;

/// <summary>
/// Publishes device state changes to MQTT as they occur.
/// </summary>
/// <param name="device">Device holding current state.</param>
/// <param name="publisher">Publisher for state payloads.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class StatePublisherWorker(
  Device device,
  StatePublisher publisher,
  ILogger<StatePublisherWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    await foreach (var payload in device.Changes.ReadAllAsync(ct))
    {
      try
      {
        await publisher.PublishAsync(payload, ct);
        LogPublishPayload(
          JsonSerializer.Serialize(payload, AppJsonContext.Default.DeviceStatePayload)
        );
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
