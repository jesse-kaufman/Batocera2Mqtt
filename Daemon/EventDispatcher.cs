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
    ["game-start"] = BatoceraEvent.GameStart,
    ["game-end"] = BatoceraEvent.GameEnd,
    ["game-selected"] = BatoceraEvent.GameSelected,
    ["system-selected"] = BatoceraEvent.SystemSelected,
    ["screensaver-start"] = BatoceraEvent.ScreensaverStart,
    ["screensaver-stop"] = BatoceraEvent.ScreensaverStop,
    ["controller-connected"] = BatoceraEvent.ControllerConnected,
    ["controller-disconnected"] = BatoceraEvent.ControllerDisconnected,
    ["shutdown"] = BatoceraEvent.Shutdown,
    ["quit"] = BatoceraEvent.Quit,
    ["sleep"] = BatoceraEvent.Sleep,
    ["wake"] = BatoceraEvent.Wake,
    ["reboot"] = BatoceraEvent.Reboot,
    ["suspend"] = BatoceraEvent.Suspend,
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
    if (!NameMap.TryGetValue(rawName, out var eventType))
    {
      LogUnhandledEvent(rawName);
      return;
    }
    foreach (var f in features.Where(f => f.Handles.Contains(eventType)))
      await f.HandleEventAsync(eventType, data, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Unhandled event: {EventName}")]
  private partial void LogUnhandledEvent(string eventName);
}
