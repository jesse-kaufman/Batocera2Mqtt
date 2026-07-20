using System.Text.Json;
using Batocera2Mqtt.Common;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features.CurrentGame.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

public sealed class SystemCatalog(AppOptions options, ILogger<SystemCatalog> logger)
{
  private readonly Dictionary<string, SystemInfo> _systems = Load(options.GameSystemsFile, logger);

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
