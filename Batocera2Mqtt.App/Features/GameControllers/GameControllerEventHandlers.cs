using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features.GameControllers;

/// <summary>
/// Handles controller-related events.
/// </summary>
/// <param name="device">Current device state.</param>
/// <param name="nameResolver">Resolves controller device paths to human-readable names.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class GameControllerEventHandlers(
  Device device,
  GameControllerNameResolver nameResolver,
  ILogger<GameControllersFeature> logger
)
{
  /// <summary>
  /// Handles <c>controller-connected</c> event from Batocera.
  /// Resolves the controller's name from its device path, increments number of
  /// controllers in attributes, and adds the controller to the list.
  /// </summary>
  /// <param name="data">Event data; <c>data[0]</c> is the controller's device path.</param>
  public Task HandleControllerConnectedAsync(string[] data)
  {
    var devicePath = data[0];
    var name = nameResolver.Resolve(devicePath);

    device.Update(null, a =>
      a with
      {
        ConnectedControllers = a.ConnectedControllers.SetItem(devicePath, name),
      }
    );
    return Task.CompletedTask;
  }

  /// <summary>
  /// Handles <c>controller-disconnected</c> event from Batocera.
  /// Decrements number of controllers in attributes and removes the controller
  /// from the list.
  /// </summary>
  /// <param name="data">Event data; <c>data[0]</c> is the controller's device path.</param>
  public Task HandleControllerDisconnectedAsync(string[] data)
  {
    var devicePath = data[0];
    LogParsedData(devicePath);

    device.Update(null, a =>
      a with
      {
        ConnectedControllers = a.ConnectedControllers.Remove(devicePath),
      }
    );
    return Task.CompletedTask;
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "Parsed data: devicePath = {DevicePath}")]
  private partial void LogParsedData(string devicePath);
}
