namespace Batocera2Mqtt.Daemon.EmulationStationApi.Models;

/// <summary>
/// Represents a media file with byte data and mimetype properties.
/// </summary>
/// <param name="Data">Media file data.</param>
/// <param name="Mimetype">Mimetype of data.</param>
public record MediaFile(ReadOnlyMemory<byte> Data, string Mimetype);
