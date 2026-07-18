using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Json;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class CurrentGameFeature(MqttConnection mqtt) : ISensorFeature
{
  private const string StateTopic = "batocera/current_game/state";
  private const string AttrsTopic = "batocera/current_game/attributes";

  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.GameStart,
      BatoceraEvent.GameEnd,
      BatoceraEvent.GameSelected,
      BatoceraEvent.GameSystemSelected,
    };

  public Task AnnounceAsync(CancellationToken ct) =>
    mqtt.PublishJsonAsync(
      "homeassistant/sensor/batocera/current_game/config",
      new SensorDiscovery(
        Name: "Current Game",
        UniqueId: "batocera_current_game",
        StateTopic: StateTopic,
        Device: DeviceInfo.Default
      ),
      AppJsonContext.Default.SensorDiscovery,
      retain: true,
      ct
    );

  private static string GameNameFrom(string[] args) =>
    args.Length > 1
      ? Path.GetFileNameWithoutExtension(string.Join(' ', args[1..])) // rejoin space-split path
      : "unknown";

  private async Task PublishGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var romFilename = args[1];
    var gameName = args[2];
    var systemId = romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

    await mqtt.PublishAsync(StateTopic, "playing", ct);
    await mqtt.PublishJsonAsync(
      AttrsTopic,
      new GameAttributes(
        RomPath: romPath,
        RomFilename: romFilename,
        CurrentGame: gameName,
        SystemId: systemId,
        SystemName: systemId, // placeholder — systems file lookup comes later
        SystemIcon: "mdi:gamepad-variant", // placeholder default
        Screensaver: false
      ),
      AppJsonContext.Default.GameAttributes,
      retain: false,
      ct
    );
  }

  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.GameStart => PublishGameStartAsync(args, ct),
      BatoceraEvent.GameEnd => mqtt.PublishAsync(StateTopic, "idle", ct),
      _ => Task.CompletedTask,
    };
}
