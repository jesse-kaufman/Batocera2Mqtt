using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Common.Json;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class CurrentGameFeature(MqttConnection mqtt, GameSystemCatalog systems)
  : ISensorFeature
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
      "test/sensor/batocera/current_game/config",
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

  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.GameStart => PublishGameStartAsync(args, ct),
      BatoceraEvent.GameEnd => mqtt.PublishAsync(StateTopic, "idle", ct),
      _ => Task.CompletedTask,
    };

  private async Task PublishGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var romFilename = args[1];
    var gameName = args[2];
    var systemId = romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

    var (systemName, systemIcon) = systems.Lookup(systemId);

    await mqtt.PublishAsync(StateTopic, "playing", ct);
    await mqtt.PublishJsonAsync(
      AttrsTopic,
      new GameAttributes(
        RomPath: romPath,
        RomFilename: romFilename,
        CurrentGame: gameName,
        SystemId: systemId,
        SystemName: systemName,
        SystemIcon: systemIcon ?? "mdi:gamepad-variant",
        Screensaver: false
      ),
      AppJsonContext.Default.GameAttributes,
      retain: false,
      ct
    );
  }
}
