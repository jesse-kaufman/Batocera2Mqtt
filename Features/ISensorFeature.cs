using Batocera2Mqtt.Common.Events;

namespace Batocera2Mqtt.Features;

public interface ISensorFeature
{
  /// <summary>
  /// List of events handled by feature.
  /// </summary>
  public IReadOnlySet<BatoceraEvent> Handles { get; }

  /// <summary>
  /// Publishes Home Assistant discovery config payload to discovery topic for sensor.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task AnnounceAsync(CancellationToken ct);

  /// <summary>
  /// Handles incoming event for feature.
  /// </summary>
  /// <param name="type">Event type.</param>
  /// <param name="data">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task HandleEventAsync(BatoceraEvent type, string[] data, CancellationToken ct);
}
