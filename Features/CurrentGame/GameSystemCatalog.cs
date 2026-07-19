using System.Text.Json;
using Batocera2Mqtt.Common.Json;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class GameSystemCatalog(IConfiguration config, ILogger<GameSystemCatalog> logger)
{
  private readonly Dictionary<string, GameSystemInfo> _systems = Load(config, logger);

  public (string Name, string Icon) Lookup(string systemId) =>
    _systems.TryGetValue(systemId, out var s)
      ? (s.Name, s.Icon)
      : (systemId.ToUpper(), "mdi:gamepad-variant");

  private static Dictionary<string, GameSystemInfo> Load(IConfiguration config, ILogger logger)
  {
    var path = config["GameSystemsFile"];
    if (path is null || !File.Exists(path))
    {
      logger.LogWarning("Systems file not found at {Path}; using defaults", path);
      return [];
    }

    return JsonSerializer.Deserialize(
        File.ReadAllText(path),
        AppJsonContext.Default.GameSystemsFile
      ) ?? [];
  }
}
