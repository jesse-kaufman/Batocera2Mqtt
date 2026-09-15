using System.Text.Json;
using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <summary>
/// Reads <c>game-systems.json</c> to provide dictionary of game system configurations.
/// </summary>
/// <param name="gameSystemsFile">Path to JSON file.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class SystemCatalog(string gameSystemsFile, ILogger<SystemCatalog> logger)
{
  private readonly Dictionary<string, SystemInfo> _systems = Load(gameSystemsFile, logger);

  /// <summary>
  /// Returns icon/name for given game system ID.
  /// </summary>
  /// <param name="systemId">Game system ID to look up.</param>
  /// <returns>Game system icon and name.</returns>
  public (string Name, string Icon) Lookup(string systemId) =>
    _systems.TryGetValue(systemId, out var s)
      ? (s.Name, s.Icon)
      : (systemId.ToUpper(), "mdi:gamepad-variant");

  private static Dictionary<string, SystemInfo> Load(string filePath, ILogger logger)
  {
    if (!File.Exists(filePath))
    {
      LogFileNotFound(filePath, logger);
      return [];
    }

    return JsonSerializer.Deserialize(
        File.ReadAllText(filePath),
        AppJsonContext.Default.GameSystemsFile
      ) ?? [];
  }

  [LoggerMessage(
    Level = LogLevel.Information,
    Message = "Game systems file not found at {FilePath}; using defaults"
  )]
  static partial void LogFileNotFound(string filePath, ILogger logger);
}
