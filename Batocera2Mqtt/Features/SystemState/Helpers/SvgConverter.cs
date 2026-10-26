using System.Diagnostics;

namespace Batocera2Mqtt.Features.SystemState.Helpers;

public sealed partial class SvgConverter(ILogger<SvgConverter> logger)
{
  /// <summary>
  /// Width and height of converted system logos, in pixels.
  /// </summary>
  private const int LogoSize = 512;

  /// <summary>
  /// Generates square SVG file with original logo centered and contained.
  /// </summary>
  /// <param name="svgPath">Path to original SVG logo.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to square SVG file.</returns>
  private static async Task<string?> MakeSquareSvgAsync(string svgPath, CancellationToken ct)
  {
    // Wrap image in square SVG container
    var square = SvgSquare.Wrap(svgPath, LogoSize);
    if (square is null)
      return null;

    var wrapped = Path.Combine(Path.GetTempPath(), $"b2m-{Guid.NewGuid():N}.svg");
    await File.WriteAllTextAsync(wrapped, square, ct);
    return wrapped;
  }

  /// <summary>
  /// Sets up arguments for `rsvg-convert` command.
  /// </summary>
  /// <param name="svgPath">Path to SVG source.</param>
  /// <param name="pngPath">Path to PNG output.</param>
  /// <param name="wrapped">Path to wrapped SVG source </param>
  /// <returns>List of arguments for `rsvg-convert`.</returns>
  private static List<string> SetupRsvgArgs(string svgPath, string pngPath, string? wrapped)
  {
    List<string> args = ["--format=png", "--background-color=none"];

    // A wrapped SVG is already square with the artwork centred, so it is
    // rendered at its natural size.
    if (wrapped is null)
      args.AddRange([$"--width={LogoSize}", $"--height={LogoSize}", "--keep-aspect-ratio"]);

    args.AddRange(["--output", pngPath, wrapped ?? svgPath]);
    return args;
  }

  /// <summary>
  /// Cleans up temporary SVG file if one was generated.
  /// </summary>
  /// <param name="wrappedSvg">Path to temporary SVG file.</param>
  private static void MaybeCleanupWrappedSvg(string? wrappedSvg)
  {
    if (wrappedSvg is null)
      return;

    try
    {
      File.Delete(wrappedSvg);
    }
    catch (IOException)
    {
      // Leaving a temp file behind is not worth masking the real result.
    }
  }

  /// <summary>
  /// Converts an SVG logo to PNG using rsvg-convert, which ships with Batocera.
  /// </summary>
  /// <param name="svgPath">Source SVG.</param>
  /// <param name="pngPath">Destination PNG in the cache directory.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Path to the converted PNG, or null when conversion failed.</returns>
  /// <exception cref="InvalidOperationException"></exception>
  public async Task<string?> ConvertSvgAsync(string svgPath, string pngPath, CancellationToken ct)
  {
    LogConvertingSvg(svgPath);

    // Theme logos are wide, so rendering straight to a square canvas pins the
    // artwork to a corner. Wrapping it centres the image first; if the source
    // has no readable dimensions, fall back to converting it as-is.
    string? wrappedSvg = null;

    try
    {
      wrappedSvg = await MakeSquareSvgAsync(svgPath, ct);
      var args = SetupRsvgArgs(svgPath, pngPath, wrappedSvg);

      Directory.CreateDirectory(Path.GetDirectoryName(pngPath)!);

      using var process =
        Process.Start(new ProcessStartInfo("rsvg-convert", args) { RedirectStandardError = true })
        ?? throw new InvalidOperationException("Could not start rsvg-convert");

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
    finally
    {
      MaybeCleanupWrappedSvg(wrappedSvg);
    }
  }

  [LoggerMessage(Level = LogLevel.Debug, Message = "Image path: {Path}")]
  private partial void LogConvertingSvg(string path);

  [LoggerMessage(Level = LogLevel.Information, Message = "Converted {Path} to PNG")]
  private partial void LogConverted(string path);

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not convert {Path}: {Error}")]
  private partial void LogConversionFailed(Exception? exception, string path, string error);
}
