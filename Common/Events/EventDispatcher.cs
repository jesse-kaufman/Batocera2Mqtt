using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Common.Events;

public sealed partial class EventDispatcher(
  IEnumerable<ISensorFeature> features,
  ILogger<EventDispatcher> logger
)
{
  private static readonly Dictionary<string, BatoceraEvent> NameMap = new()
  {
    ["game-start"] = BatoceraEvent.GameStart,
    ["game-end"] = BatoceraEvent.GameEnd,
    ["game-selected"] = BatoceraEvent.GameSelected,
    ["game-system-selected"] = BatoceraEvent.GameSystemSelected,
  };

  public async Task DispatchAsync(string rawName, string[] args, CancellationToken ct)
  {
    if (!NameMap.TryGetValue(rawName, out var type))
    {
      LogUnhandledEvent(rawName);
      return;
    }
    foreach (var f in features.Where(f => f.Handles.Contains(type)))
      await f.HandleEventAsync(type, args, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Unhandled event: {EventName}")]
  private partial void LogUnhandledEvent(string eventName);
}
