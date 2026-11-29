using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Discovery;

namespace Batocera2Mqtt.Daemon;

public interface IFeature
{
  /// <summary>
  /// List of events handled by feature.
  /// </summary>
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; }

  /// <summary>
  /// List of sensor definitions for discovery announcements.
  /// </summary>
  public IReadOnlyList<IEntityDefinition> Entities { get; }

  /// <summary>
  /// Set of commands handled by feature.
  /// </summary>
  public IReadOnlySet<BatoceraCommand> Commands => new HashSet<BatoceraCommand>();

  /// <summary>
  /// Publishes Home Assistant discovery config payload to discovery topic for entities.
  /// </summary>
  /// <param name="discovery">Discovery publisher from daemon.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task AnnounceAsync(DiscoveryPublisher discovery, CancellationToken stoppingToken) =>
    Task.WhenAll(Entities.Select(e => e.AnnounceAsync(discovery, stoppingToken)));

  /// <summary>
  /// Handles incoming event for feature.
  /// </summary>
  /// <param name="type">Event type.</param>
  /// <param name="data">Event data.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task HandleEventAsync(BatoceraEvent type, string[] data, CancellationToken stoppingToken);

  /// <summary>
  /// Handles incoming command for feature.
  /// </summary>
  /// <param name="command">Command type.</param>
  /// <param name="argument">Text after the first <c>:</c> in the payload (e.g. <c>down</c> in <c>input:down</c>), or null.</param>
  /// <param name="stoppingToken">Cancellation token.</param>
  public Task HandleCommandAsync(
    BatoceraCommand command,
    string? argument,
    CancellationToken stoppingToken
  ) => Task.CompletedTask;
}
