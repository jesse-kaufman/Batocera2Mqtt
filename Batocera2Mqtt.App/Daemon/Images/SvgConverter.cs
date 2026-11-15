using System.Diagnostics;

namespace Batocera2Mqtt.Daemon.Images;

public sealed partial class SvgConverter(ILogger<SvgConverter> logger)
{
  /// <summary>
  /// Width and height of converted platform logos, in pixels.
  /// </summary>
  private const int LogoSize = 512;

  /// <summary>
  /// Sets up arguments for `rsvg-convert` command.
  /// </summary>
  /// <param name="svgPath">Path to SVG source.</param>
  /// <param name="pngPath">Path to PNG output.</param>
  /// <param name="isWrapped">
  /// True when a wrapped (squared) SVG is piped through stdin instead of reading
  /// <paramref name="svgPath"/>.
  /// </param>
  /// <returns>List of arguments for `rsvg-convert`.</returns>
  private static List<string> SetupRsvgArgs(string svgPath, string pngPath, bool isWrapped)
  {
    List<string> args = ["--format=png", "--background-color=none", "--output", pngPath];

    // A wrapped SVG is already square with the artwork centred, so it is
    // rendered at its natural size and read from stdin (no input file argument).
    if (!isWrapped)
      args.AddRange([
        $"--width={LogoSize}",
        $"--height={LogoSize}",
        "--keep-aspect-ratio",
        svgPath,
      ]);

    return args;
  }

  /// <summary>
  /// Converts an SVG logo to PNG using rsvg-convert, which ships with Batocera.
  /// </summary>
  /// <param name="svgPath">Source SVG.</param>
  /// <param name="pngPath">Destination PNG in the cache directory.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to the converted PNG, or null when conversion failed.</returns>
  public async Task<string?> ConvertSvgAsync(string svgPath, string pngPath, CancellationToken ct)
  {
    LogConvertingSvg(svgPath);

    try
    {
      // Theme logos are wide, so rendering straight to a square canvas pins the
      // artwork to a corner. Wrapping it centres the image first; if the source
      // has no readable dimensions, fall back to converting it as-is.
      var wrappedSvg = SvgSquare.Wrap(svgPath, LogoSize);
      var args = SetupRsvgArgs(svgPath, pngPath, wrappedSvg is not null);

      Directory.CreateDirectory(Path.GetDirectoryName(pngPath)!);

      using var process =
        Process.Start(
          new ProcessStartInfo("rsvg-convert", args)
          {
            RedirectStandardError = true,
            RedirectStandardInput = wrappedSvg is not null,
          }
        ) ?? throw new InvalidOperationException("Could not start rsvg-convert");

      if (wrappedSvg is not null)
      {
        await process.StandardInput.WriteAsync(wrappedSvg.AsMemory(), ct);
        process.StandardInput.Close();
      }

      var stderr = await process.StandardError.ReadToEndAsync(ct);
      await process.WaitForExitAsync(ct);

      if (process.ExitCode == 0 && File.Exists(pngPath))
      {
        LogConverted(svgPath);
        return pngPath;
      }

      LogConversionFailed(null, svgPath, stderr.Trim());
      return null;
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogConversionFailed(ex, svgPath, ex.Message);
      return null;
    }
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "Image path: {Path}")]
  private partial void LogConvertingSvg(string path);

  [LoggerMessage(Level = LogLevel.Information, Message = "Converted {Path} to PNG")]
  private partial void LogConverted(string path);

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not convert {Path}: {Error}")]
  private partial void LogConversionFailed(Exception? exception, string path, string error);
}
