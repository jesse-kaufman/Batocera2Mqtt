using System.Diagnostics;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Captures the screen as a JPEG with ffmpeg's X11 grabber, the same way
/// <c>batocera-screenshot</c> does, but without its screen flash and without
/// saving to <c>/userdata/screenshots</c>.
/// </summary>
/// <param name="logger">Logger instance.</param>
public sealed partial class ScreenCapture(ILogger<ScreenCapture> logger)
{
  /// <summary>
  /// Batocera's own ffmpeg, called by full path: it has the <c>x11grab</c> device,
  /// and another ffmpeg earlier on the PATH may not.
  /// </summary>
  private const string Ffmpeg = "/usr/bin/ffmpeg";

  /// <summary>
  /// Batocera script that prints the X display to capture (e.g. <c>:0</c>).
  /// </summary>
  private const string GetDisplayCommand = "getLocalXDisplay";

  /// <summary>
  /// Maximum width of screenshots, in pixels. Smaller screens keep their size.
  /// </summary>
  private const int MaxWidth = 960;

  /// <summary>
  /// JPEG quality scale for ffmpeg's <c>-q:v</c>, from 2 (best) to 31 (worst).
  /// </summary>
  private const int Quality = 5;

  /// <summary>
  /// Captures the screen.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>JPEG bytes, or null if the capture failed.</returns>
  public async Task<byte[]?> CaptureAsync(CancellationToken ct)
  {
    try
    {
      var display = (await RunAsync(GetDisplayCommand, [], null, ct)) is { } output
        ? System.Text.Encoding.UTF8.GetString(output).Trim()
        : null;

      if (string.IsNullOrEmpty(display))
      {
        LogNoDisplay();
        return null;
      }

      var image = await RunAsync(Ffmpeg, GetFfmpegArgs(display), display, ct);
      if (image is { Length: > 0 })
        return image;

      return null;
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogCaptureFailed(ex, ex.Message);
      return null;
    }
  }

  /// <summary>
  /// Runs a program and returns its standard output, or null if it exited with an error.
  /// </summary>
  /// <param name="fileName">Program to run.</param>
  /// <param name="args">Arguments.</param>
  /// <param name="display">X display to set as <c>DISPLAY</c>, or null to leave it unset.</param>
  /// <param name="ct">Cancellation token; kills the process when cancelled.</param>
  /// <returns>Standard output bytes, or null on a non-zero exit code.</returns>
  private async Task<byte[]?> RunAsync(
    string fileName,
    IEnumerable<string> args,
    string? display,
    CancellationToken ct
  )
  {
    var startInfo = new ProcessStartInfo(fileName, args)
    {
      RedirectStandardOutput = true,
      RedirectStandardError = true,
    };
    if (display is not null)
      startInfo.Environment["DISPLAY"] = display;

    using var process =
      Process.Start(startInfo)
      ?? throw new InvalidOperationException($"Could not start {fileName}");

    try
    {
      // Read both pipes together so neither fills up and blocks the process.
      var stdoutTask = ReadAllBytesAsync(process.StandardOutput.BaseStream, ct);
      var stderrTask = process.StandardError.ReadToEndAsync(ct);

      var stdout = await stdoutTask;
      var stderr = await stderrTask;
      await process.WaitForExitAsync(ct);

      if (process.ExitCode != 0)
      {
        LogCaptureFailed(null, $"{fileName} exited with {process.ExitCode}: {stderr.Trim()}");
        return null;
      }

      return stdout;
    }
    catch (OperationCanceledException)
    {
      process.Kill(entireProcessTree: true);
      throw;
    }
  }

  /// <summary>
  /// Reads a stream to the end.
  /// </summary>
  /// <param name="stream">Stream to read.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>All bytes read.</returns>
  private static async Task<byte[]> ReadAllBytesAsync(Stream stream, CancellationToken ct)
  {
    await using var buffer = new MemoryStream();
    await stream.CopyToAsync(buffer, ct);
    return buffer.ToArray();
  }

  /// <summary>
  /// Sets up arguments for <c>ffmpeg</c>: grab one frame of the X display, shrink
  /// it to <see cref="MaxWidth"/> without upscaling, and write it as JPEG to stdout.
  /// </summary>
  /// <param name="display">X display to capture, e.g. <c>:0</c>.</param>
  /// <returns>List of arguments for <c>ffmpeg</c>.</returns>
  private static List<string> GetFfmpegArgs(string display) =>
    [
      "-hide_banner",
      "-loglevel",
      "error",
      "-f",
      "x11grab",
      "-i",
      display,
      "-frames:v",
      "1",
      "-vf",
      $"scale='min({MaxWidth},iw)':-2",
      "-c:v",
      "mjpeg",
      "-q:v",
      Quality.ToString(),
      "-pix_fmt",
      "yuvj420p",
      "-f",
      "mjpeg",
      "pipe:1",
    ];

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not find X display to capture")]
  private partial void LogNoDisplay();

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not capture screenshot: {Error}")]
  private partial void LogCaptureFailed(Exception? exception, string error);
}
