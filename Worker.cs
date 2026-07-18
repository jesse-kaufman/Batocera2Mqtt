using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt;

public sealed class MqttWorker(MqttConnection mqtt, IEnumerable<ISensorFeature> features)
  : BackgroundService
{
  protected override async Task ExecuteAsync(CancellationToken ct)
  {
    await mqtt.ConnectAsync(ct);
    foreach (var f in features)
      await f.AnnounceAsync(ct);
    await Task.Delay(Timeout.Infinite, ct);
  }
}
