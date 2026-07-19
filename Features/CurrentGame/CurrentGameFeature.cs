using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features.Device;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class CurrentGameFeature(
  DeviceState deviceState,
  GameSystemCatalog systems,
  DiscoveryPublisher discovery
) : ISensorFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.GameStart,
      BatoceraEvent.GameEnd,
      BatoceraEvent.GameSelected,
      BatoceraEvent.GameSystemSelected,
    };

  /// <inheritdoc />
  public Task AnnounceAsync(CancellationToken ct)
  {
    discovery.AnnounceSensorAsync(
      "current_game",
      new SensorDiscovery
      {
        Name = "Current Game",
        StateTopic = null,
        ValueTemplate = "{{ value_json.attributes.current_game | default('none') }}",
      },
      ct
    );

    discovery.AnnounceSensorAsync(
      "game_system",
      new SensorDiscovery
      {
        Name = "Game System",
        StateTopic = null,
        Icon = "mdi:gamepad-variant",
        ValueTemplate = "{{ value_json.attributes.system_name | default('none') }}",
      },
      ct
    );
    return Task.CompletedTask;
  }

  //
  // Main sensor discovery moves to DeviceFeature; CurrentGame will announce
  // per-attribute sensors (value_template ones) here later
  //

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.GameStart => HandleGameStartAsync(args, ct),
      BatoceraEvent.GameEnd => HandleGameEndAsync(ct),
      BatoceraEvent.GameSelected => HandleGameSelectedAsync(args, ct),
      BatoceraEvent.GameSystemSelected => HandleGameSystemSelectedAsync(args, ct),
      _ => Task.CompletedTask,
    };

  private static string GetSystemId(string romPath) =>
    romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

  /// <summary>
  /// Handles <c>system-selected</c> event. Leaves device state as-is and updates attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleGameSystemSelectedAsync(string[] args, CancellationToken ct)
  {
    var systemId = args[0];
    var (systemName, systemIcon) = systems.Lookup(systemId);

    return deviceState.UpdateAsync(
      DeviceStatus.Idle,
      a =>
        a with
        {
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          Screensaver = false,
        },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-selected</c> event. Leaves device state as-is and updates attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleGameSelectedAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var romFilename = args[1];
    var gameTitle = args[2];
    var systemId = GetSystemId(romPath);
    var (systemName, systemIcon) = systems.Lookup(systemId);

    return deviceState.UpdateAsync(
      DeviceStatus.Idle,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = romFilename,
          CurrentGame = gameTitle,
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          Screensaver = false,
        },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-start</c> event. Sets device state to "playing" and updates device attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var romFilename = args[1];
    var gameTitle = args[2];
    var systemId = GetSystemId(romPath);
    var (systemName, systemIcon) = systems.Lookup(systemId);

    await deviceState.UpdateAsync(
      DeviceStatus.Playing,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = romFilename,
          CurrentGame = gameTitle,
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          Screensaver = false,
        },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-end</c> event. Sets device state to "idle" and updates attributes.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleGameEndAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(
      DeviceStatus.Idle,
      a => a with { RomPath = null, RomFilename = null, CurrentGame = null },
      ct
    );
}
