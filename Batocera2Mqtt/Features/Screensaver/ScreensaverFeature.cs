using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.Screensaver;

/// <summary>
/// Handles screensaver-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="eventHandlers">Screensaver event handlers.</param>
public sealed class ScreensaverFeature(
  DeviceConfig deviceIdentity,
  ScreensaverEventHandlers eventHandlers
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.ScreensaverStart, BatoceraEvent.ScreensaverStop };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "screensaver",
      new DiscoverySensor
      {
        Name = "Screensaver",
        Icon = "mdi:controller",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.screensaver | default('none') }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.ScreensaverStart => eventHandlers.HandleScreensaverStartAsync(),
      BatoceraEvent.ScreensaverStop => eventHandlers.HandleScreensaverStopAsync(),
      _ => Task.CompletedTask,
    };
}
