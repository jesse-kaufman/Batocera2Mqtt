using System.Xml.Linq;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Models;

/// <summary>
/// A game entry read from EmulationStation's gamelist snapshot.
/// </summary>
/// <param name="Name">Formatted game title.</param>
/// <param name="ThumbnailPath">Path to the game's cover art thumbnail.</param>
public sealed record GameXmlEntry(string Name, string? ThumbnailPath);

/// <summary>
/// Reads the gamelist snapshot EmulationStation writes for the currently running
/// game, giving direct access to values like the formatted title and cover art
/// path without deriving them from the ROM filename.
/// </summary>
/// <param name="options">App options holding the snapshot path.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class GameInfo(AppOptions options, ILogger<GameInfo> logger)
{
  /// <summary>
  /// Reads the current game entry from the gamelist snapshot.
  /// </summary>
  /// <returns>The game entry, or null when unavailable or unreadable.</returns>
  public GameXmlEntry? Read()
  {
    if (!File.Exists(options.GameXmlPath))
      return null;

    try
    {
      var game = XDocument.Load(options.GameXmlPath).Descendants("game").FirstOrDefault();
      if (game is null)
        return null;

      var name = game.Element("name")?.Value;
      if (string.IsNullOrWhiteSpace(name))
        return null;

      var thumbnailPath = game.Element("thumbnail")?.Value;

      return new GameXmlEntry(
        name,
        !string.IsNullOrWhiteSpace(thumbnailPath) && File.Exists(thumbnailPath)
          ? thumbnailPath
          : null
      );
    }
    catch (Exception ex) when (ex is IOException or System.Xml.XmlException)
    {
      LogReadFailed(ex, options.GameXmlPath);
      return null;
    }
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "Could not read game list snapshot {Path}")]
  private partial void LogReadFailed(Exception exception, string path);
}
