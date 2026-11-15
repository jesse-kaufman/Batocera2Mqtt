using System.Diagnostics;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace Batocera2Mqtt.Tests.Images;

public sealed class CoverResizerTests : IDisposable
{
  private readonly string _cacheDirectory = Path.Combine(
    Path.GetTempPath(),
    $"b2m-covers-{Guid.NewGuid():N}"
  );

  private CoverResizer CreateResizer() =>
    new(
      new AppOptions { CoverCacheDirectory = _cacheDirectory },
      NullLogger<CoverResizer>.Instance
    );

  public void Dispose()
  {
    if (Directory.Exists(_cacheDirectory))
      Directory.Delete(_cacheDirectory, recursive: true);
  }

  /// <summary>
  /// Creates a solid-colour PNG with ffmpeg, or returns null when ffmpeg isn't installed.
  /// </summary>
  private static byte[]? CreatePng(int width, int height)
  {
    try
    {
      using var process = Process.Start(
        new ProcessStartInfo(
          "ffmpeg",
          [
            "-hide_banner",
            "-loglevel",
            "error",
            "-f",
            "lavfi",
            "-i",
            $"color=red:s={width}x{height}",
            "-frames:v",
            "1",
            "-f",
            "image2pipe",
            "-c:v",
            "png",
            "pipe:1",
          ]
        )
        {
          RedirectStandardOutput = true,
        }
      )!;
      using var output = new MemoryStream();
      process.StandardOutput.BaseStream.CopyTo(output);
      process.WaitForExit();
      return process.ExitCode == 0 ? output.ToArray() : null;
    }
    catch (System.ComponentModel.Win32Exception)
    {
      return null;
    }
  }

  [Fact]
  public async Task Returns_original_when_conversion_fails()
  {
    var cover = new MediaFile(new byte[] { 1, 2, 3 }, "image/png");

    var result = await CreateResizer().ResizeAsync(cover, default);

    Assert.Same(cover, result);
    Assert.Empty(Directory.Exists(_cacheDirectory) ? Directory.GetFiles(_cacheDirectory) : []);
  }

  [Fact]
  public async Task Resizes_to_jpeg_and_caches_result()
  {
    var png = CreatePng(1024, 768);
    if (png is null)
      return; // ffmpeg not installed

    var resizer = CreateResizer();
    var result = await resizer.ResizeAsync(new MediaFile(png, "image/png"), default);

    Assert.Equal("image/jpeg", result.Mimetype);
    Assert.Equal(new byte[] { 0xFF, 0xD8 }, result.Data[..2].ToArray());
    Assert.Single(Directory.GetFiles(_cacheDirectory, "*.jpg"));
    Assert.Empty(Directory.GetFiles(_cacheDirectory, "*.tmp"));

    var cached = await resizer.ResizeAsync(new MediaFile(png, "image/png"), default);
    Assert.Equal(result.Data.ToArray(), cached.Data.ToArray());
  }
}
