using System.Text.Json;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Common;

/// <summary>
/// Reads <c>game-systems.json</c> to provide dictionary of game system configurations.
/// </summary>
/// <param name="options">App options with path to JSON file.</param>
/// <param name="logger">Logger instance.</param>
public sealed class SystemCatalog(AppOptions options, ILogger<SystemCatalog> logger)
{
  private readonly Dictionary<string, SystemInfo> _systems = Load(options.GameSystemsFile, logger);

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
    if (filePath is null || !File.Exists(filePath))
    {
      logger.LogWarning("Game systems file not found at {FilePath}; using defaults", filePath);
      return [];
    }

    return JsonSerializer.Deserialize(
        File.ReadAllText(filePath),
        AppJsonContext.Default.GameSystemsFile
      ) ?? [];
  }
}
