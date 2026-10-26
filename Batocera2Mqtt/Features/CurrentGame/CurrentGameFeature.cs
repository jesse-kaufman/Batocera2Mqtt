using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Features.SystemState;
using Batocera2Mqtt.Features.SystemState.Helpers;
using Batocera2Mqtt.Features.SystemState.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Handles game-related events/commands.
/// </summary>
/// <param name="deviceIdentity">Device identity information for state/command topics.</param>
/// <param name="device">Current device state.</param>
/// <param name="systems">Game system catalog.</param>
/// <param name="esClient">EmulationStation API client.</param>
/// <param name="images">Publisher for cover art and system logos.</param>
/// <param name="gameInfo">Reader for `/tmp/game.xml`.</param>
/// <param name="imageHelper">Image utility class.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class CurrentGameFeature(
  DeviceConfig deviceIdentity,
  Device device,
  SystemCatalog systems,
  EmulationStationApiClient esClient,
  ImagePublisher images,
  GameInfo gameInfo,
  ImageHelpers imageHelper,
  ILogger<CurrentGameFeature> logger
) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } =
    new HashSet<BatoceraEvent>
    {
      BatoceraEvent.GameStart,
      BatoceraEvent.GameEnd,
      BatoceraEvent.GameSelected,
      BatoceraEvent.SystemSelected,
    };

  /// <inheritdoc />
  public IReadOnlySet<BatoceraCommand> Commands { get; } =
    new HashSet<BatoceraCommand> { BatoceraCommand.Quit };

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "current_game_title",
      new DiscoverySensor
      {
        Name = "Current game title",
        Icon = "mdi:controller",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.current_game | default('No game selected') }}",
      }
    ),
    Entity.Create(
      "current_game_cover",
      new DiscoveryImage
      {
        Name = "Current game cover",
        Icon = "mdi:image",
        ImageTopic = deviceIdentity.CurrentGameImageTopic,
      }
    ),
    Entity.Create(
      "selected_system_logo",
      new DiscoveryImage
      {
        Name = "Selected system logo",
        Icon = "mdi:image",
        ImageTopic = deviceIdentity.SelectedSystemLogoTopic,
      }
    ),
    Entity.Create(
      "selected_system",
      new DiscoverySensor
      {
        Name = "Selected system",
        Icon = "mdi:gamepad-variant",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.system_name | default('No system selected') }}",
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
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) =>
    type switch
    {
      BatoceraEvent.GameStart => HandleGameStartAsync(data, stoppingToken),
      BatoceraEvent.GameEnd => HandleGameEndAsync(stoppingToken),
      BatoceraEvent.GameSelected => HandleGameSelectedAsync(data, stoppingToken),
      BatoceraEvent.SystemSelected => HandleSystemSelectedAsync(data, stoppingToken),
      _ => Task.CompletedTask,
    };

  /// <inheritdoc />
  public Task HandleCommandAsync(BatoceraCommand command, CancellationToken stoppingToken)
  {
    LogCommandReceived(command);
    return esClient.QuitGameAsync(stoppingToken);
  }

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

    device.Update(
      DeviceState.Idle,
      a =>
        a with
        {
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          SelectedGame = null,
        }
    );

    await images.PublishSystemLogoAsync(await imageHelper.FindSystemLogoAsync(systemId, ct), ct);
    await images.PublishGameCoverAsync(null, ct);
    return;
  }

  /// <summary>
  /// Handles <c>game-selected</c> event.
  /// Leaves device state as-is and updates game-related attributes.
  /// </summary>
  /// <param name="args">Event data: system ID, ROM path, game title.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task HandleGameSelectedAsync(string[] args, CancellationToken ct)
  {
    var systemId = args[0];
    var romPath = args[1];
    var (systemName, systemIcon) = systems.Lookup(systemId);
    var selectedGame = gameInfo.Read(romPath)?.Name ?? args[2];

    // Skip updating selected game if screensaver is active
    if (device.Attributes.Screensaver)
      return;

    LogParsedData(romPath, systemId, systemName, "null", selectedGame);

    device.Update(
      DeviceState.Idle,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = Path.GetFileName(romPath),
          SelectedGame = selectedGame,
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
        }
    );

    await Task.WhenAll(
      images.PublishGameCoverAsync(imageHelper.FindCover(romPath), ct),
      images.PublishSystemLogoAsync(await imageHelper.FindSystemLogoAsync(systemId, ct), ct)
    );
    return;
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
    var romFilename = args[1];
    var currentGame = gameInfo.Read(romPath)?.Name ?? args[2];

    LogParsedData(romPath, systemId, systemName, currentGame, currentGame);

    device.Update(
      DeviceState.Playing,
      a =>
        a with
        {
          RomPath = romPath,
          RomFilename = romFilename,
          CurrentGame = currentGame,
          SelectedGame = currentGame,
          SystemId = systemId,
          SystemName = systemName,
          SystemIcon = systemIcon,
          LastGameStart = DateTime.UtcNow,
        }
    );

    await Task.WhenAll(
      images.PublishGameCoverAsync(imageHelper.FindCover(romPath), ct),
      images.PublishSystemLogoAsync(await imageHelper.FindSystemLogoAsync(systemId, ct), ct)
    );

    return;
  }

  /// <summary>
  /// Handles <c>game-end</c> event.
  /// Sets device state to "idle", nulls game-related attributes, and sets
  /// last game end time.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleGameEndAsync(CancellationToken ct)
  {
    LogParsedData("null", "not changed", "not changed", "null", "null");

    device.Update(
      DeviceState.Idle,
      a =>
        a with
        {
          RomPath = null,
          RomFilename = null,
          CurrentGame = null,
          LastGameEnd = DateTime.UtcNow,
        }
    );

    return images.PublishGameCoverAsync(null, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Game command received: {Command}")]
  private partial void LogCommandReceived(BatoceraCommand command);

  [LoggerMessage(
    Level = LogLevel.Debug,
    Message = "Parsed data: romPath = {RomPath}, systemId = {SystemId}, systemName = {SystemName}, currentGame = {CurrentGame}, selectedGame = {SelectedGame}"
  )]
  private partial void LogParsedData(
    string romPath,
    string systemId,
    string systemName,
    string currentGame,
    string selectedGame
  );
}
