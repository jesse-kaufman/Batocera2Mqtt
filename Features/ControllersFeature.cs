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
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.controller_count | default('none') }}",
        JsonAttributesTemplate =
          "{{ {'connected_controllers': value_json.attributes.connected_controllers} | tojson }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] data, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.ControllerConnected => HandleControllerConnectedAsync(data, ct),
      BatoceraEvent.ControllerDisconnected => HandleControllerDisconnectedAsync(data, ct),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>controller-connected</c> event from Batocera.
  /// Increments number of controllers in attributes and adds controller to list.
  /// </summary>
  /// <param name="data">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleControllerConnectedAsync(string[] data, CancellationToken ct) =>
    device.UpdateAsync(
      null,
      a =>
        a with
        {
          ControllerCount = device.Attributes.ControllerCount + 1,
          ConnectedControllers = a.ConnectedControllers.Add(data[0]),
        },
      ct
    );

  /// <summary>
  /// Handles <c>controller-disconnected</c> event from Batocera.
  /// Decrements number of controllers in attributes and removes controller from list.
  /// </summary>
  /// <param name="data">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleControllerDisconnectedAsync(string[] data, CancellationToken ct)
  {
    var count = device.Attributes.ControllerCount;

    await device.UpdateAsync(
      null,
      a =>
        a with
        {
          ControllerCount = count > 0 ? count - 1 : 0,
          ConnectedControllers = a.ConnectedControllers.Remove(data[0]),
        },
      ct
    );
  }
}
