using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Mqtt;

namespace Batocera2Mqtt.Daemon;

public partial class MqttWorker(
  MqttConnection mqtt,
  IEnumerable<IFeature> features,
  DiscoveryPublisher discovery,
  ILogger<MqttWorker> logger
) : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    await mqtt.ConnectAsync(ct);
    foreach (var f in features)
      await f.AnnounceAsync(discovery, ct);
    var count = features.Count();
    LogFeatures(count);
    await Task.Delay(Timeout.Infinite, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "MQTT connected to {Count}")]
  private partial void LogFeatures(int count);
}
