using System.Collections.Concurrent;
using System.Security.Cryptography;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Options;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Publishes game cover art and platform logos to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topics.</param>
/// <param name="options">App options holding the default image path.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ImagePublisher(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  AppOptions options,
  ILogger<ImagePublisher> logger
) : IDisposable
{
  /// <summary>
  /// How long the selected game must stay selected before its cover is
  /// published, so scrolling through a game list only publishes the game the
  /// cursor stops on.
  /// </summary>
  private static readonly TimeSpan SelectedGameCoverDelay = TimeSpan.FromMilliseconds(300);

  /// <summary>
  /// Guards <see cref="_pendingSelectedGameCover"/>.
  /// </summary>
  private readonly Lock _pendingLock = new();

  /// <summary>
  /// Serializes publishes to the selected game cover topic, so a delayed publish
  /// can't land after a newer immediate one.
  /// </summary>
  private readonly SemaphoreSlim _selectedGameCoverGate = new(1, 1);

  /// <summary>
  /// Cancels the delayed selected game cover publish that is waiting, if any.
  /// The delayed publish disposes it when it finishes.
  /// </summary>
  [System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Usage",
    "CA2213:Disposable fields should be disposed",
    Justification = "Owned and disposed by PublishSelectedGameCoverLaterAsync."
  )]
  private CancellationTokenSource? _pendingSelectedGameCover;

  /// <summary>
  /// Default image bytes, read from disk on first use.
  /// </summary>
  private byte[]? _defaultImage;

  /// <summary>
  /// SHA-256 of the last image published to each topic, so an unchanged image
  /// (e.g. the same platform logo for every game in a platform) isn't sent again.
  /// Images are retained, so the broker still holds the last one.
  /// </summary>
  private readonly ConcurrentDictionary<string, byte[]> _lastPublished = new(
    StringComparer.Ordinal
  );

  /// <summary>
  /// Publishes cover art for the running game, falling back to the default
  /// image when none is found or no game is running.
  /// </summary>
  /// <param name="cover">Cover image from the API, or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishCurrentGameCoverAsync(MediaFile? cover, CancellationToken ct) =>
    PublishAsync(
      deviceIdentity.CurrentGameImageTopic,
      cover?.Data.ToArray(),
      "current game cover",
      ct
    );

  /// <summary>
  /// Publishes cover art for the selected game now, falling back to the default
  /// image when none is found or no game is selected. Cancels any delayed
  /// publish from <see cref="ScheduleSelectedGameCover"/>.
  /// </summary>
  /// <param name="cover">Cover image from the API, or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishSelectedGameCoverAsync(MediaFile? cover, CancellationToken ct)
  {
    CancelPendingSelectedGameCover();

    await _selectedGameCoverGate.WaitAsync(ct);
    try
    {
      await PublishAsync(
        deviceIdentity.SelectedGameImageTopic,
        cover?.Data.ToArray(),
        "selected game cover",
        ct
      );
    }
    finally
    {
      _selectedGameCoverGate.Release();
    }
  }

  /// <summary>
  /// Publishes cover art for the selected game once it has stayed selected for
  /// <see cref="SelectedGameCoverDelay"/>. A later call, or an immediate
  /// <see cref="PublishSelectedGameCoverAsync"/>, cancels it, so the cover is
  /// only fetched and published for the game the cursor stops on.
  /// </summary>
  /// <param name="getCover">Fetches the cover; only called once the delay has passed.</param>
  /// <param name="ct">Cancellation token.</param>
  public void ScheduleSelectedGameCover(
    Func<CancellationToken, Task<MediaFile?>> getCover,
    CancellationToken ct
  )
  {
    var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    lock (_pendingLock)
    {
      _pendingSelectedGameCover?.Cancel();
      _pendingSelectedGameCover = cts;
    }

    _ = PublishSelectedGameCoverLaterAsync(getCover, cts);
  }

  /// <summary>
  /// Waits out the delay, then fetches and publishes the selected game cover
  /// unless it was cancelled in the meantime.
  /// </summary>
  /// <param name="getCover">Fetches the cover.</param>
  /// <param name="cts">Source for this publish's cancellation; disposed when done.</param>
  private async Task PublishSelectedGameCoverLaterAsync(
    Func<CancellationToken, Task<MediaFile?>> getCover,
    CancellationTokenSource cts
  )
  {
    var token = cts.Token;
    try
    {
      await Task.Delay(SelectedGameCoverDelay, token);
      var cover = await getCover(token);

      await _selectedGameCoverGate.WaitAsync(token);
      try
      {
        // Cancellation is always requested before an immediate publish takes
        // the gate, so checking here keeps a superseded cover from landing.
        token.ThrowIfCancellationRequested();
        await PublishAsync(
          deviceIdentity.SelectedGameImageTopic,
          cover?.Data.ToArray(),
          "selected game cover",
          token
        );
      }
      finally
      {
        _selectedGameCoverGate.Release();
      }
    }
    catch (OperationCanceledException)
    {
      // Superseded by a newer selection, or shutting down.
    }
    catch (Exception ex)
    {
      LogPublishFailed(ex, "selected game cover");
    }
    finally
    {
      lock (_pendingLock)
      {
        if (_pendingSelectedGameCover == cts)
          _pendingSelectedGameCover = null;
      }

      cts.Dispose();
    }
  }

  /// <summary>
  /// Cancels the delayed selected game cover publish, if one is waiting.
  /// </summary>
  private void CancelPendingSelectedGameCover()
  {
    lock (_pendingLock)
    {
      _pendingSelectedGameCover?.Cancel();
      _pendingSelectedGameCover = null;
    }
  }

  /// <summary>
  /// Publishes cover art for the game shown by the screensaver, falling back to
  /// the default image when none is found.
  /// </summary>
  /// <param name="cover">Cover image from the API, or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishScreensaverGameCoverAsync(MediaFile? cover, CancellationToken ct) =>
    PublishAsync(
      deviceIdentity.ScreensaverGameImageTopic,
      cover?.Data.ToArray(),
      "screensaver game cover",
      ct
    );

  /// <summary>
  /// Publishes the logo for the selected platform, falling back to the default image
  /// when the theme has no matching logo.
  /// </summary>
  /// <param name="platformLogoPath">Platform logo path or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishPlatformLogoAsync(string? platformLogoPath, CancellationToken ct) =>
    PublishLogoAsync(deviceIdentity.SelectedPlatformLogoTopic, platformLogoPath, ct);

  /// <summary>
  /// Publishes the logo for the platform of the game shown by the screensaver,
  /// falling back to the default image when the theme has no matching logo.
  /// </summary>
  /// <param name="platformLogoPath">Platform logo path or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishScreensaverPlatformLogoAsync(string? platformLogoPath, CancellationToken ct) =>
    PublishLogoAsync(deviceIdentity.ScreensaverPlatformLogoTopic, platformLogoPath, ct);

  /// <summary>
  /// Reads a platform logo from disk and publishes it to a topic, falling back to
  /// the default image when it is missing or unreadable.
  /// </summary>
  /// <param name="topic">Topic to publish on.</param>
  /// <param name="platformLogoPath">Platform logo path or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishLogoAsync(string topic, string? platformLogoPath, CancellationToken ct)
  {
    byte[]? logo = null;
    if (platformLogoPath is not null)
    {
      try
      {
        logo = await File.ReadAllBytesAsync(platformLogoPath, ct);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
        LogReadFailed(ex, platformLogoPath);
      }
    }

    await PublishAsync(topic, logo, platformLogoPath ?? "platform logo", ct);
  }

  /// <summary>
  /// Resets all images to the default, for when the device powers down or sleeps.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public async Task ResetAsync(CancellationToken ct)
  {
    await PublishAsync(deviceIdentity.CurrentGameImageTopic, null, "current game cover", ct);
    await PublishSelectedGameCoverAsync(null, ct);
    await PublishAsync(deviceIdentity.SelectedPlatformLogoTopic, null, "platform logo", ct);
    await PublishAsync(
      deviceIdentity.ScreensaverGameImageTopic,
      null,
      "screensaver game cover",
      ct
    );
    await PublishAsync(
      deviceIdentity.ScreensaverPlatformLogoTopic,
      null,
      "screensaver platform logo",
      ct
    );
  }

  /// <summary>
  /// Publishes an image to a topic, falling back to the configured default when
  /// no image was found.
  /// </summary>
  /// <param name="topic">Topic to publish on.</param>
  /// <param name="image">Image bytes, or null to use the default.</param>
  /// <param name="source">Description of the image for logging.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishAsync(string topic, byte[]? image, string source, CancellationToken ct)
  {
    if (image is null)
    {
      source = options.DefaultImage;
      image = await GetDefaultImageAsync(ct);
      if (image is null)
        return;
    }

    var hash = SHA256.HashData(image);
    if (
      _lastPublished.TryGetValue(topic, out var lastHash) && hash.AsSpan().SequenceEqual(lastHash)
    )
    {
      LogUnchanged(source);
      return;
    }

    try
    {
      await mqtt.PublishBinaryAsync(topic, image, ct, retain: true);
      _lastPublished[topic] = hash;
      LogPublished(source, image.Length);
    }
    catch (OperationCanceledException)
    {
      throw;
    }
    catch (Exception ex)
    {
      LogPublishFailed(ex, source);
    }
  }

  /// <summary>
  /// Gets the default image, reading it from disk the first time. A failed read
  /// is retried on the next call.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Default image bytes, or null if it could not be read.</returns>
  private async Task<byte[]?> GetDefaultImageAsync(CancellationToken ct)
  {
    if (_defaultImage is not null)
      return _defaultImage;

    try
    {
      return _defaultImage = await File.ReadAllBytesAsync(options.DefaultImage, ct);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      LogReadFailed(ex, options.DefaultImage);
      return null;
    }
  }

  /// <inheritdoc />
  public void Dispose()
  {
    CancelPendingSelectedGameCover();
    _selectedGameCoverGate.Dispose();
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Published image {Path} ({Bytes} bytes)")]
  private partial void LogPublished(string path, int bytes);

  [LoggerMessage(Level = LogLevel.Debug, Message = "Image {Path} unchanged; not publishing")]
  private partial void LogUnchanged(string path);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not publish image {Path}")]
  private partial void LogPublishFailed(Exception exception, string path);

  [LoggerMessage(Level = LogLevel.Error, Message = "Could not read image {Path}")]
  private partial void LogReadFailed(Exception exception, string path);
}
