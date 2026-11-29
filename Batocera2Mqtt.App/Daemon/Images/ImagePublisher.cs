using System.Collections.Concurrent;
using System.Security.Cryptography;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Daemon.State;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Publishes game cover art, game backdrops and platform logos to Home Assistant.
/// </summary>
/// <param name="mqtt">MQTT connection for publishing.</param>
/// <param name="deviceIdentity">Device identity for the image topics.</param>
/// <param name="device">Device state, for the <c>backdrop_source</c> and <c>platform_logo_source</c> attributes.</param>
/// <param name="options">App options holding the default image path.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class ImagePublisher(
  MqttConnection mqtt,
  DeviceConfig deviceIdentity,
  Device device,
  AppOptions options,
  ILogger<ImagePublisher> logger
) : IDisposable
{
  /// <summary>
  /// How long the selected game must stay selected before its cover and backdrop
  /// are published, so scrolling through a game list only publishes the game the
  /// cursor stops on.
  /// </summary>
  private static readonly TimeSpan SelectedGameCoverDelay = TimeSpan.FromMilliseconds(300);

  /// <summary>
  /// Guards <see cref="_pendingSelectedGameCover"/>.
  /// </summary>
  private readonly Lock _pendingLock = new();

  /// <summary>
  /// Serializes publishes to the selected game cover and game backdrop topics, so a
  /// delayed publish can't land after a newer immediate one.
  /// </summary>
  private readonly SemaphoreSlim _selectedGameGate = new(1, 1);

  /// <summary>
  /// Backdrop of the selected game (also the running game while playing), put
  /// back when the screensaver stops. Only changed while holding
  /// <see cref="_selectedGameGate"/>.
  /// </summary>
  private Backdrop? _gameBackdrop;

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
  /// Publishes cover art and backdrop for the selected game now, falling back to
  /// the default image for each when none is found or no game is selected. Cancels
  /// any delayed publish from <see cref="ScheduleSelectedGame"/>.
  /// </summary>
  /// <param name="cover">Cover image from the API, or null if not found.</param>
  /// <param name="backdrop">Backdrop from the API, or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishSelectedGameAsync(
    MediaFile? cover,
    Backdrop? backdrop,
    CancellationToken ct
  )
  {
    CancelPendingSelectedGameCover();

    await _selectedGameGate.WaitAsync(ct);
    try
    {
      await PublishSelectedGameImagesAsync(cover, backdrop, ct);
    }
    finally
    {
      _selectedGameGate.Release();
    }
  }

  /// <summary>
  /// Publishes cover art and backdrop for the selected game once it has stayed
  /// selected for <see cref="SelectedGameCoverDelay"/>. A later call, or an
  /// immediate <see cref="PublishSelectedGameAsync"/>, cancels it, so they are
  /// only fetched and published for the game the cursor stops on.
  /// </summary>
  /// <param name="getCover">Fetches the cover; only called once the delay has passed.</param>
  /// <param name="getBackdrop">Fetches the backdrop; only called once the delay has passed.</param>
  /// <param name="ct">Cancellation token.</param>
  public void ScheduleSelectedGame(
    Func<CancellationToken, Task<MediaFile?>> getCover,
    Func<CancellationToken, Task<Backdrop?>> getBackdrop,
    CancellationToken ct
  )
  {
    var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    lock (_pendingLock)
    {
      _pendingSelectedGameCover?.Cancel();
      _pendingSelectedGameCover = cts;
    }

    _ = PublishSelectedGameLaterAsync(getCover, getBackdrop, cts);
  }

  /// <summary>
  /// Waits out the delay, then fetches and publishes the selected game's cover and
  /// backdrop unless it was cancelled in the meantime.
  /// </summary>
  /// <param name="getCover">Fetches the cover.</param>
  /// <param name="getBackdrop">Fetches the backdrop.</param>
  /// <param name="cts">Source for this publish's cancellation; disposed when done.</param>
  private async Task PublishSelectedGameLaterAsync(
    Func<CancellationToken, Task<MediaFile?>> getCover,
    Func<CancellationToken, Task<Backdrop?>> getBackdrop,
    CancellationTokenSource cts
  )
  {
    var token = cts.Token;
    try
    {
      await Task.Delay(SelectedGameCoverDelay, token);
      // Both fetches start before either is awaited, so they run together.
      var coverTask = getCover(token);
      var backdropTask = getBackdrop(token);
      var cover = await coverTask;
      var backdrop = await backdropTask;

      await _selectedGameGate.WaitAsync(token);
      try
      {
        // Cancellation is always requested before an immediate publish takes
        // the gate, so checking here keeps a superseded game's images from landing.
        token.ThrowIfCancellationRequested();
        await PublishSelectedGameImagesAsync(cover, backdrop, token);
      }
      finally
      {
        _selectedGameGate.Release();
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
  /// Publishes the selected game's cover and backdrop, remembering the backdrop
  /// for when the screensaver stops. Callers hold <see cref="_selectedGameGate"/>.
  /// </summary>
  /// <param name="cover">Cover image, or null for the default image.</param>
  /// <param name="backdrop">Backdrop, or null for the default image.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishSelectedGameImagesAsync(
    MediaFile? cover,
    Backdrop? backdrop,
    CancellationToken ct
  )
  {
    _gameBackdrop = backdrop;
    await PublishAsync(
      deviceIdentity.SelectedGameImageTopic,
      cover?.Data.ToArray(),
      "selected game cover",
      ct
    );
    await PublishBackdropAsync(backdrop, ct);
  }

  /// <summary>
  /// Publishes the backdrop of the game shown by the screensaver, falling back to
  /// the default image when none is found. The selected game's backdrop is put
  /// back by <see cref="RestoreGameBackdropAsync"/>.
  /// </summary>
  /// <param name="backdrop">Backdrop from the API, or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishScreensaverBackdropAsync(Backdrop? backdrop, CancellationToken ct)
  {
    await _selectedGameGate.WaitAsync(ct);
    try
    {
      await PublishBackdropAsync(backdrop, ct);
    }
    finally
    {
      _selectedGameGate.Release();
    }
  }

  /// <summary>
  /// Puts the selected game's backdrop back, for when the screensaver stops.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public async Task RestoreGameBackdropAsync(CancellationToken ct)
  {
    await _selectedGameGate.WaitAsync(ct);
    try
    {
      await PublishBackdropAsync(_gameBackdrop, ct);
    }
    finally
    {
      _selectedGameGate.Release();
    }
  }

  /// <summary>
  /// Publishes a backdrop, falling back to the default image, and sets the
  /// <c>backdrop_source</c> attribute to match: the media it was taken from, or
  /// null for the default image.
  /// </summary>
  /// <param name="backdrop">Backdrop, or null for the default image.</param>
  /// <param name="ct">Cancellation token.</param>
  private async Task PublishBackdropAsync(Backdrop? backdrop, CancellationToken ct)
  {
    await PublishAsync(
      deviceIdentity.GameBackdropTopic,
      backdrop?.Image.Data.ToArray(),
      backdrop is null ? "game backdrop" : $"game backdrop ({backdrop.Source})",
      ct
    );

    var source = backdrop?.Source;
    if (device.Attributes.BackdropSource != source)
      device.Update(null, a => a with { BackdropSource = source });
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
  /// Publishes a screenshot of the running game, or the default image when no game is running.
  /// </summary>
  /// <param name="screenshot">Screenshot JPEG bytes, or null for the default image.</param>
  /// <param name="ct">Cancellation token.</param>
  public Task PublishScreenshotAsync(byte[]? screenshot, CancellationToken ct) =>
    PublishAsync(deviceIdentity.ScreenshotImageTopic, screenshot, "screenshot", ct);

  /// <summary>
  /// Publishes the logo for the selected platform, falling back to the default image
  /// when the theme has no matching logo, and sets the <c>platform_logo_source</c>
  /// attribute to match: the platform ID, or null for the default image.
  /// </summary>
  /// <param name="platformId">Platform the logo is for.</param>
  /// <param name="platformLogoPath">Platform logo path or null if not found.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task PublishPlatformLogoAsync(
    string? platformId,
    string? platformLogoPath,
    CancellationToken ct
  )
  {
    var isLogo = await PublishLogoAsync(
      deviceIdentity.SelectedPlatformLogoTopic,
      platformLogoPath,
      ct
    );

    var source = isLogo ? platformId : null;
    if (device.Attributes.PlatformLogoSource != source)
      device.Update(null, a => a with { PlatformLogoSource = source });
  }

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
  /// <returns>True if the logo was published, false if it fell back to the default image.</returns>
  private async Task<bool> PublishLogoAsync(
    string topic,
    string? platformLogoPath,
    CancellationToken ct
  )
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
    return logo is not null;
  }

  /// <summary>
  /// Resets all images to the default, for when the device powers down or sleeps.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public async Task ResetAsync(CancellationToken ct)
  {
    await PublishAsync(deviceIdentity.CurrentGameImageTopic, null, "current game cover", ct);
    await PublishSelectedGameAsync(null, null, ct);
    await PublishPlatformLogoAsync(null, null, ct);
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
    await PublishScreenshotAsync(null, ct);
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
    _selectedGameGate.Dispose();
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
