using Batocera2Mqtt.Common.Events;

namespace Batocera2Mqtt.Features;

public interface ISensorFeature
{
  public IReadOnlySet<BatoceraEvent> Handles { get; }
  public Task AnnounceAsync(CancellationToken ct); // Publish HA discovery configs
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct);
}
