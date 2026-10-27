namespace Batocera2Mqtt.Daemon.EmulationStation.Models;

/// <summary>
/// A game entry read from EmulationStation's gamelist snapshot.
/// </summary>
/// <param name="Path">Full path to the ROM.</param>
/// <param name="Name">Formatted game title.</param>
/// <param name="ThumbnailPath">Path to the game's cover art thumbnail.</param>
public sealed record GameXmlEntry(string Path, string Name, string? ThumbnailPath);
