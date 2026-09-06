using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles controller-related events.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
public sealed class ControllersFeature(DeviceIdentity deviceIdentity, Device device) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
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
        ValueTemplate = "{{ value_json.attributes.connected_controllers | join(', ') }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] data, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.ControllerConnected => HandleControllerConnectedAsync(data),
      BatoceraEvent.ControllerDisconnected => HandleControllerDisconnectedAsync(data),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>controller-connected</c> event from Batocera.
  /// Increments number of controllers in attributes and adds controller to list.
  /// </summary>
  /// <param name="data">Event data.</param>
  private Task HandleControllerConnectedAsync(string[] data)
  {
    device.Update(null, a => a with { ConnectedControllers = a.ConnectedControllers.Add(data[0]) });
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>controller-disconnected</c> event from Batocera.
  /// Decrements number of controllers in attributes and removes controller from list.
  /// </summary>
  /// <param name="data">Event data.</param>
  private Task HandleControllerDisconnectedAsync(string[] data)
  {
    device.Update(
      null,
      a => a with { ConnectedControllers = a.ConnectedControllers.Remove(data[0]) }
    );
    return Task.CompletedTask;
  }
}
