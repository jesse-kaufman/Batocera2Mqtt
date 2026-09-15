using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Daemon;

public sealed partial class EventDispatcher(
  IEnumerable<IFeature> features,
  ILogger<EventDispatcher> logger
)
{
  /// <summary>
  /// Maps Batocera event strings to the corresponding BatoceraEvent values.
  /// </summary>
  private static readonly Dictionary<string, BatoceraEvent> NameMap = new()
  {
    // Current game feature
    ["game-start"] = BatoceraEvent.GameStart,
    ["game-end"] = BatoceraEvent.GameEnd,
    ["game-selected"] = BatoceraEvent.GameSelected,
    ["system-selected"] = BatoceraEvent.SystemSelected,
    // Screensaver feature
    ["screensaver-start"] = BatoceraEvent.ScreensaverStart,
    ["screensaver-stop"] = BatoceraEvent.ScreensaverStop,
    // Settings feature
    ["settings-changed"] = BatoceraEvent.SettingsChanged,
    ["controls-changed"] = BatoceraEvent.ControlsChanged,
    // Controllers feature
    ["controller-connected"] = BatoceraEvent.ControllerConnected,
    ["controller-disconnected"] = BatoceraEvent.ControllerDisconnected,
    // Power feature
    ["quit"] = BatoceraEvent.Quit,
    ["reboot"] = BatoceraEvent.Reboot,
    ["resume"] = BatoceraEvent.Resume,
    ["shutdown"] = BatoceraEvent.Shutdown,
    ["sleep"] = BatoceraEvent.Sleep,
    ["suspend"] = BatoceraEvent.Suspend,
    ["wake"] = BatoceraEvent.Wake,
    // Achievements
    ["achievements"] = BatoceraEvent.Achievements,
  };

  /// <summary>
  /// Handles incoming events from Batocera and dispatches the associated feature's
  /// event handler using the mapping above.
  /// </summary>
  /// <param name="rawName">Raw string value of name.</param>
  /// <param name="data">Additional data sent by Batocera.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task DispatchAsync(string rawName, string[] data, CancellationToken ct)
  {
#pragma warning disable CA1873
    LogEventReceived(rawName, string.Join(", ", data));
#pragma warning restore CA1873

    if (!NameMap.TryGetValue(rawName, out var eventType))
    {
      LogUnhandledEvent(rawName);
      return;
    }

    foreach (var f in features.Where(f => f.HandledEvents.Contains(eventType)))
      await f.HandleEventAsync(eventType, data, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Unhandled event: {EventName}")]
  private partial void LogUnhandledEvent(string eventName);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Handling event: {EventName}")]
  private partial void LogHandledEvent(string eventName);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Received event: {EventName}; data = {Data}")]
  private partial void LogEventReceived(string eventName, string data);
}
