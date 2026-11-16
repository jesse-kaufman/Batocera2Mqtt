using Batocera2Mqtt.Daemon.EmulationStation.Models;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Backdrop image for a game, and the media it was taken from.
/// </summary>
/// <param name="Image">Resized image.</param>
/// <param name="Source">Media it was taken from, e.g. <c>fanart</c> or <c>screenshot</c>.</param>
public sealed record Backdrop(MediaFile Image, string Source);
