using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.GameControllers;

/// <summary>
/// Handles controller-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="eventHandlers">Event handlers for game controller events.</param>
public sealed partial class GameControllersFeature(
  DeviceConfig deviceIdentity,
  GameControllerEventHandlers eventHandlers
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.ControllerConnected,
      BatoceraEvent.ControllerDisconnected,
    };

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.ControllerConnected => eventHandlers.HandleControllerConnectedAsync(data),
      BatoceraEvent.ControllerDisconnected => eventHandlers.HandleControllerDisconnectedAsync(data),
      _ => Task.CompletedTask,
    };
}
