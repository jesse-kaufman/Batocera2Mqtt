using Batocera2Mqtt.Features;

namespace Batocera2Mqtt.Common.Events;

public sealed class EventDispatcher(
  IEnumerable<ISensorFeature> features,
  ILogger<EventDispatcher> logger
)
{
  private static readonly Dictionary<string, BatoceraEvent> NameMap = new()
  {
    ["game-start"] = BatoceraEvent.GameStart,
    ["game-end"] = BatoceraEvent.GameEnd,
    ["game-selected"] = BatoceraEvent.GameSelected,
    ["system-selected"] = BatoceraEvent.GameSystemSelected,
    // add as features need them
  };

  public async Task DispatchAsync(string rawName, string[] args, CancellationToken ct)
  {
    if (!NameMap.TryGetValue(rawName, out var type))
    {
      logger.LogDebug("Unhandled event: {Event}", rawName);
      return;
    }
    foreach (var f in features.Where(f => f.Handles.Contains(type)))
      await f.HandleEventAsync(type, args, ct);
  }
}
