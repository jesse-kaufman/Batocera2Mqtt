using System.Xml.Linq;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.EmulationStation;

/// <summary>
/// A game entry read from EmulationStation's gamelist snapshot.
/// </summary>
/// <param name="Path">Full path to the ROM.</param>
/// <param name="Name">Formatted game title.</param>
/// <param name="ThumbnailPath">Path to the game's cover art thumbnail.</param>
public sealed record GameXmlEntry(string Path, string Name, string? ThumbnailPath);

/// <summary>
/// Reads temporary `game.xml` generated on game start.
/// </summary>
/// <param name="options">App options holding the snapshot path.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class GameInfo(AppOptions options, ILogger<GameInfo> logger)
{
  /// <summary>
  /// Reads the game entry from `game.xml`, verifying it matches the given ROM
  /// path. Guards against acting on a stale snapshot left behind from a
  /// previous game.
  /// </summary>
  /// <param name="romPath">Expected ROM path.</param>
  /// <returns>The game entry, or null when unavailable, unreadable, or stale.</returns>
  public GameXmlEntry? Read(string romPath) =>
    ReadEntry(g => (string?)g.Element("path") == romPath);

  /// <summary>
  /// Reads whatever game entry is currently in `game.xml`, without checking it
  /// against an expected ROM path. Used at startup to discover a game already
  /// running before any event has reported its path.
  /// </summary>
  /// <returns>The game entry, or null when unavailable or unreadable.</returns>
  public GameXmlEntry? ReadCurrent() => ReadEntry(static _ => true);

  /// <summary>
  /// Loads `game.xml` and returns the first <c>game</c> element matching
  /// <paramref name="predicate"/>, parsed into a <see cref="GameXmlEntry"/>.
  /// </summary>
  /// <param name="predicate">Filter selecting which game element to read.</param>
  private GameXmlEntry? ReadEntry(Func<XElement, bool> predicate)
  {
    if (!File.Exists(options.GameXmlPath))
      return null;

    try
    {
      var game = XDocument.Load(options.GameXmlPath).Descendants("game").FirstOrDefault(predicate);
      if (game is null)
        return null;

      var path = game.Element("path")?.Value;
      var name = game.Element("name")?.Value;
      if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(name))
        return null;

      var thumbnailPath = game.Element("thumbnail")?.Value;

      return new GameXmlEntry(
        path,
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

  [LoggerMessage(Level = LogLevel.Debug, Message = "Could not read game.xml {Path}")]
  private partial void LogReadFailed(Exception exception, string path);
}
