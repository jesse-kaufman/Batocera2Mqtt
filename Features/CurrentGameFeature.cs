using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Features;

/// <summary>
/// Handles game-related events/commands.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
/// <param name="systems">Game system catalog.</param>
public sealed class CurrentGameFeature(
  DeviceIdentity deviceIdentity,
  Device device,
  SystemCatalog systems
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.GameStart,
      BatoceraEvent.GameEnd,
      BatoceraEvent.GameSelected,
      BatoceraEvent.SystemSelected,
    };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "current_game",
      new DiscoverySensor
      {
        Name = "Current game",
        Icon = "mdi:controller",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.current_game | default('none') }}",
      }
    ),
    Entity.Create(
      "game_system",
      new DiscoverySensor
      {
        Name = "Game system",
        Icon = "mdi:gamepad-variant",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.system_name | default('none') }}",
      }
    ),
    Entity.Create(
      "quit",
      new DiscoveryButton
      {
        Name = "Quit game",
        Icon = "mdi:close",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "quit",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.GameStart => HandleGameStartAsync(args, ct),
      BatoceraEvent.GameEnd => HandleGameEndAsync(ct),
      BatoceraEvent.GameSelected => HandleGameSelectedAsync(args, ct),
      BatoceraEvent.SystemSelected => HandleSystemSelectedAsync(args, ct),
      _ => Task.CompletedTask,
    };

  // --- Private Helpers ---

  /// <summary>
  /// Parses system ID from ROM path.
  /// </summary>
  /// <param name="romPath">Path to parse.</param>
  /// <returns>Batocera system ID.</returns>
  private static string GetSystemId(string romPath) =>
    romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";

  /// <summary>
  /// Handles <c>system-selected</c> event.
  /// Leaves device state as-is and sets game system-related attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleSystemSelectedAsync(string[] args, CancellationToken ct)
  {
    var systemId = args[0];
    var (systemName, systemIcon) = systems.Lookup(systemId);

    await device.UpdateAsync(
      null,
      a => a with { SystemId = systemId, SystemName = systemName, SystemIcon = systemIcon },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-selected</c> event.
  /// Leaves device state as-is and updates game-related attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleGameSelectedAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var systemId = GetSystemId(romPath);
    var (systemName, systemIcon) = systems.Lookup(systemId);

    await device.UpdateAsync(
      null,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = args[1],
          SelectedGame = args[2],
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
        },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-start</c> event.
  /// Sets device state to "playing", updates game-related attributes,
  /// and sets last game start time.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var systemId = GetSystemId(romPath);
    var (systemName, systemIcon) = systems.Lookup(systemId);

    await device.UpdateAsync(
      DeviceState.Playing,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = args[1],
          CurrentGame = args[2],
          SelectedGame = args[2],
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          LastGameStart = DateTime.UtcNow,
        },
      ct
    );
  }

  /// <summary>
  /// Handles <c>game-end</c> event.
  /// Sets device state to "idle", nulls game-related attributes, and sets
  /// last game end time.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleGameEndAsync(CancellationToken ct) =>
    device.UpdateAsync(
      DeviceState.Idle,
      a =>
        a with
        {
          RomPath = null,
          RomFilename = null,
          CurrentGame = null,
          LastGameEnd = DateTime.UtcNow,
        },
      ct
    );
}
