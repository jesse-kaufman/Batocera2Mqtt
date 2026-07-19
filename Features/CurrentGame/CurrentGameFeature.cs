using Batocera2Mqtt.Common.Events;
using Batocera2Mqtt.Features.CurrentGame.Models;
using Batocera2Mqtt.Features.Device;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class CurrentGameFeature(DeviceState deviceState, GameSystemCatalog systems)
  : ISensorFeature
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
  public Task AnnounceAsync(CancellationToken ct) => Task.CompletedTask;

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
      _ => Task.CompletedTask,
    };

  /// <summary>
  /// Handles <c>game-start</c> event. Sets device state to "playing" and updates device attributes.
  /// </summary>
  /// <param name="args">Event data.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleGameStartAsync(string[] args, CancellationToken ct)
  {
    var romPath = args[0];
    var romFilename = args[1];
    var gameName = args[2];
    var systemId = romPath.Split('/').ElementAtOrDefault(3) ?? "unknown";
    var (systemName, systemIcon) = systems.Lookup(systemId);

    await deviceState.UpdateAsync(
      "playing",
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = romFilename,
          CurrentGame = gameName,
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
      "idle",
      a => a with { RomPath = null, RomFilename = null, CurrentGame = null },
      ct
    );
}
