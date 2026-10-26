using Batocera2Mqtt.Daemon.Commands;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Startup;

namespace Batocera2Mqtt.Daemon;

/// <summary>
/// Listens for commands published to the device command topic.
/// </summary>
/// <param name="mqtt">MQTT connection for subscribing.</param>
/// <param name="deviceIdentity">Device identity for command topic.</param>
/// <param name="dispatcher">Dispatcher for incoming commands.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class MqttCommandListener(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  CommandDispatcher dispatcher,
  ILogger<MqttCommandListener> logger
) : BackgroundService
{
  protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
    StartupRetry.RunAsync(
      token =>
        mqtt.SubscribeAsync(
          deviceIdentity.CommandTopic,
          async payload =>
          {
            try
            {
              await dispatcher.DispatchAsync(payload, token);
            }
            catch (Exception ex)
            {
              LogCommandFailed(ex, payload);
            }
          },
          token
        ),
      "Subscribing to the command topic",
      logger,
      stoppingToken
    );

  [LoggerMessage(Level = LogLevel.Error, Message = "Failed to handle command: {Payload}")]
  private partial void LogCommandFailed(Exception ex, string payload);
}
