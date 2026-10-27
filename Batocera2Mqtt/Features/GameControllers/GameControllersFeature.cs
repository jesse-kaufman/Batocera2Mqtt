using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.GameControllers;

/// <summary>
/// Handles controller-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
/// <param name="nameResolver">Resolves controller device paths to human-readable names.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class GameControllersFeature(
  DeviceConfig deviceIdentity,
  Device device,
  GameControllerNameResolver nameResolver,
  ILogger<GameControllersFeature> logger
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.ControllerConnected,
      BatoceraEvent.ControllerDisconnected,
    };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "controller_count",
      new DiscoverySensor
      {
        Name = "Controller Count",
        StateTopic = deviceIdentity.StateTopic,
        UnitOfMeasurement = "controller(s)",
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.controller_count | int(0) }}",
      }
    ),
    Entity.Create(
      "connected_controllers",
      new DiscoverySensor
      {
        Name = "Connected Controllers",
        StateTopic = deviceIdentity.StateTopic,
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.connected_controllers.values() | join(', ') }}",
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
      BatoceraEvent.ControllerConnected => HandleControllerConnectedAsync(data),
      BatoceraEvent.ControllerDisconnected => HandleControllerDisconnectedAsync(data),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>controller-connected</c> event from Batocera.
  /// Resolves the controller's name from its device path, increments number of
  /// controllers in attributes, and adds the controller to the list.
  /// </summary>
  /// <param name="data">Event data; <c>data[0]</c> is the controller's device path.</param>
  private Task HandleControllerConnectedAsync(string[] data)
  {
    var devicePath = data[0];
    var name = nameResolver.Resolve(devicePath);

    device.Update(
      null,
      a => a with { ConnectedControllers = a.ConnectedControllers.SetItem(devicePath, name) }
    );
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>controller-disconnected</c> event from Batocera.
  /// Decrements number of controllers in attributes and removes the controller
  /// from the list.
  /// </summary>
  /// <param name="data">Event data; <c>data[0]</c> is the controller's device path.</param>
  private Task HandleControllerDisconnectedAsync(string[] data)
  {
    var devicePath = data[0];
    LogParsedData(devicePath);

    device.Update(
      null,
      a => a with { ConnectedControllers = a.ConnectedControllers.Remove(devicePath) }
    );
    return Task.CompletedTask;
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "Parsed data: devicePath = {DevicePath}")]
  private partial void LogParsedData(string devicePath);
}
