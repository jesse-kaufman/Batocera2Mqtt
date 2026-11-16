using System.Diagnostics;
using System.Security.Cryptography;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Shrinks game covers before they are published. Scraped covers are often
/// several hundred KB, far larger than Home Assistant displays them, so each one
/// is scaled down and re-encoded as JPEG with ffmpeg, which ships with Batocera
/// (its build has no WebP encoder).
/// Results are cached by the source image's hash, so each cover is converted once.
/// </summary>
/// <param name="options">App options holding the cover cache directory.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class CoverResizer(AppOptions options, ILogger<CoverResizer> logger)
{
  /// <summary>
  /// Maximum width and height of resized covers, in pixels. Smaller covers keep their size.
  /// </summary>
  private const int MaxSize = 512;

  /// <summary>
  /// JPEG quality scale for ffmpeg's <c>-q:v</c>, from 2 (best) to 31 (worst);
  /// 3 is roughly quality 85 in other tools.
  /// </summary>
  private const int Quality = 3;

  private const string Mimetype = "image/jpeg";

  /// <summary>
  /// Returns a resized JPEG copy of a cover, converting and caching it on first use.
  /// </summary>
  /// <param name="cover">Cover from the EmulationStation API.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Resized cover, or <paramref name="cover"/> unchanged if conversion failed.</returns>
  public Task<MediaFile> ResizeAsync(MediaFile cover, CancellationToken ct) =>
    ResizeAsync(cover, MaxSize, ct);

  /// <summary>
  /// Returns a resized JPEG copy of an image, shrunk to fit <paramref name="maxSize"/>,
  /// converting and caching it on first use.
  /// </summary>
  /// <param name="cover">Image from the EmulationStation API.</param>
  /// <param name="maxSize">Maximum width and height, in pixels.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Resized image, or <paramref name="cover"/> unchanged if conversion failed.</returns>
  public async Task<MediaFile> ResizeAsync(MediaFile cover, int maxSize, CancellationToken ct)
  {
    var hash = Convert.ToHexStringLower(SHA256.HashData(cover.Data.Span));
    // Covers keep their original cache names; other sizes are cached alongside them.
    var name = maxSize == MaxSize ? hash : $"{hash}-{maxSize}";
    var cachePath = Path.Combine(options.CoverCacheDirectory, $"{name}.jpg");

    try
    {
      if (!File.Exists(cachePath) && !await ConvertAsync(cover, maxSize, cachePath, ct))
        return cover;

      var resized = await File.ReadAllBytesAsync(cachePath, ct);
      LogResized(cover.Data.Length, resized.Length);
      return new MediaFile(resized, Mimetype);
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogResizeFailed(ex, ex.Message);
      return cover;
    }
  }

  /// <summary>
  /// Converts a cover to JPEG with ffmpeg, writing to a temporary file first so a
  /// failed or cancelled conversion never leaves a partial file in the cache.
  /// </summary>
  /// <param name="cover">Cover to convert.</param>
  /// <param name="maxSize">Maximum width and height, in pixels.</param>
  /// <param name="cachePath">Destination in the cover cache.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>True if the converted cover was written to <paramref name="cachePath"/>.</returns>
  private async Task<bool> ConvertAsync(
    MediaFile cover,
    int maxSize,
    string cachePath,
    CancellationToken ct
  )
  {
    Directory.CreateDirectory(options.CoverCacheDirectory);
    var tempPath = $"{cachePath}.{Path.GetRandomFileName()}.tmp";

    try
    {
      using var process =
        Process.Start(
          new ProcessStartInfo("ffmpeg", GetFfmpegArgs(tempPath, maxSize))
          {
            RedirectStandardInput = true,
            RedirectStandardError = true,
          }
        ) ?? throw new InvalidOperationException("Could not start ffmpeg");

      // Read stderr while writing stdin so neither pipe fills up and blocks ffmpeg.
      var stderrTask = process.StandardError.ReadToEndAsync(ct);
      await process.StandardInput.BaseStream.WriteAsync(cover.Data, ct);
      process.StandardInput.Close();

      var stderr = await stderrTask;
      await process.WaitForExitAsync(ct);

      if (process.ExitCode != 0 || !File.Exists(tempPath))
      {
        LogResizeFailed(null, stderr.Trim());
        return false;
      }

      File.Move(tempPath, cachePath, overwrite: true);
      return true;
    }
    finally
    {
      File.Delete(tempPath);
    }
  }

  /// <summary>
  /// Sets up arguments for <c>ffmpeg</c>: read the image from stdin, shrink it to
  /// fit <paramref name="maxSize"/> without upscaling, and write one JPEG frame.
  /// Transparency is dropped, as JPEG has none.
  /// </summary>
  /// <param name="outputPath">Path to write the JPEG to.</param>
  /// <param name="maxSize">Maximum width and height, in pixels.</param>
  /// <returns>List of arguments for <c>ffmpeg</c>.</returns>
  private static List<string> GetFfmpegArgs(string outputPath, int maxSize) =>
    [
      "-hide_banner",
      "-loglevel",
      "error",
      "-i",
      "pipe:0",
      "-vf",
      $"scale='min({maxSize},iw)':'min({maxSize},ih)':force_original_aspect_ratio=decrease",
      "-frames:v",
      "1",
      "-c:v",
      "mjpeg",
      "-q:v",
      Quality.ToString(),
      "-pix_fmt",
      "yuvj420p",
      "-f",
      "mjpeg",
      "-y",
      outputPath,
    ];

  [LoggerMessage(Level = LogLevel.Debug, Message = "Resized cover from {Before} to {After} bytes")]
  private partial void LogResized(int before, int after);

  [LoggerMessage(
    Level = LogLevel.Warning,
    Message = "Could not resize cover, publishing original: {Error}"
  )]
  private partial void LogResizeFailed(Exception? exception, string error);
}
