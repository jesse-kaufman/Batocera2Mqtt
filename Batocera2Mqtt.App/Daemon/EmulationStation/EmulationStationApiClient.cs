using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Batocera2Mqtt.Daemon.EmulationStation.Models;

namespace Batocera2Mqtt.Daemon.EmulationStation;

public sealed partial class EmulationStationApiClient(
  HttpClient http,
  ILogger<EmulationStationApiClient> logger
)
{
  //
  // --- Batocera Commands ---
  //
  /// <summary>
  /// Sends request to shut down Batocera.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  public Task QuitGameAsync(CancellationToken ct = default) => DoGetCommandAsync("emukill", ct);

  /// <summary>
  /// Sends a controller input to EmulationStation, as if the button was pressed.
  /// </summary>
  /// <param name="input">Input name from the controller mapping (e.g. <c>down</c>, <c>a</c>).</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>True if successful, otherwise false.</returns>
  public Task<bool> SendInputAsync(string input, CancellationToken ct = default)
  {
    var uri = new Uri("input", UriKind.Relative);
    return TryRequestAsync(
      async () =>
      {
        using var content = new StringContent(input, System.Text.Encoding.UTF8, "text/plain");
        using var response = await http.PostAsync(uri, content, ct);
        response.EnsureSuccessStatusCode();
        return true;
      },
      "input",
      ct
    );
  }

  //
  // --- Game System Methods---
  //

  /// <summary>
  /// Gets specified game system info from API.
  /// </summary>
  /// <param name="gameSystemId">ID of game system to retrieve.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns><c><see cref="GameSystem"/></c> or <c>default</c> if it failed.</returns>
  public Task<GameSystem?> GetGameSystemAsync(
    string gameSystemId,
    CancellationToken ct = default
  ) =>
    GetAsync(
      $"systems/{Uri.EscapeDataString(gameSystemId)}",
      EmulationStationApiJsonContext.Default.GameSystem,
      ct
    );

  /// <summary>
  /// Gets game system logo from API.
  /// </summary>
  /// <param name="systemId">Game system ID to fetch logo for.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns><see cref="Image"/> with data and mimetype.</returns>
  public Task<MediaFile?> GetGameSystemLogoAsync(string systemId, CancellationToken ct = default) =>
    GetMediaAsync($"systems/{Uri.EscapeDataString(systemId)}/logo", ct);

  //
  // --- Game  Methods---
  //

  /// <summary>
  /// Gets current running game from API.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Current running game as <c><see cref="Game"/></c> or <c>default</c> if it failed</returns>
  public Task<Game?> GetRunningGameAsync(CancellationToken ct = default) =>
    TryRequestAsync(
      async () =>
      {
        using var response = await http.GetAsync(new Uri("runningGame", UriKind.Relative), ct);
        response.EnsureSuccessStatusCode();

        // ES returns 201 + { "msg": "NO GAME RUNNING" } when no game is running
        if (response.StatusCode == HttpStatusCode.Created)
          return null;

        return await response.Content.ReadFromJsonAsync(
          EmulationStationApiJsonContext.Default.Game,
          ct
        );
      },
      "runningGame",
      ct
    );

  /// <summary>
  /// Gets specified game  info from API.
  /// </summary>
  /// <param name="gameSystemId">Game system ID for game.</param>
  /// <param name="gameId">ID of game to retrieve.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns><c><see cref="Game"/></c> or <c>default</c> if it failed.</returns>
  public Task<Game?> GetGameAsync(
    string gameSystemId,
    string gameId,
    CancellationToken ct = default
  ) =>
    GetAsync(
      $"systems/{Uri.EscapeDataString(gameSystemId)}/games/{Uri.EscapeDataString(gameId)}",
      EmulationStationApiJsonContext.Default.Game,
      ct
    );

  /// <summary>
  /// Gets game image from API.
  /// </summary>
  /// <param name="systemId">Game system ID of the game.</param>
  /// <param name="gameId">Game ID to fetch media for.</param>
  /// <param name="mediaType">Game media type to retrieve.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns><see cref="Image"/> with data and mimetype.</returns>
  public Task<MediaFile?> GetGameMediaAsync(
    string systemId,
    string gameId,
    GameMediaType mediaType,
    CancellationToken ct = default
  ) =>
    GetMediaAsync(
      $"systems/{Uri.EscapeDataString(systemId)}/games/{Uri.EscapeDataString(gameId)}/media/{mediaType.ToString().ToLowerInvariant()}",
      ct
    );

  //
  // --- Private Methods ---
  //

  /// <summary>
  /// Performs a GET request to the EmulationStation API and returns any data
  /// deserialized to the type passed to <paramref name="typeInfo"/>.
  /// </summary>
  /// <typeparam name="T">Data type after deserialization.</typeparam>
  /// <param name="endpoint">API endpoint relative to base address in HTTP client.</param>
  /// <param name="typeInfo">Data type after deserialization.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Response data as <see cref="T"/> or <c>default</c> if it failed</returns>
  private Task<T?> GetAsync<T>(string endpoint, JsonTypeInfo<T> typeInfo, CancellationToken ct) =>
    TryRequestAsync(
      () => http.GetFromJsonAsync(new Uri(endpoint, UriKind.Relative), typeInfo, ct),
      endpoint,
      ct
    );

  /// <summary>
  /// Gets an image from EmulationStation API.
  /// </summary>
  /// <param name="endpoint">Endpoint for image request.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns><see cref="MediaFile"/> with data and mimetype.</returns>
  private Task<MediaFile?> GetMediaAsync(string endpoint, CancellationToken ct) =>
    TryRequestAsync(
      async () =>
      {
        using var response = await http.GetAsync(new Uri(endpoint, UriKind.Relative), ct);
        response.EnsureSuccessStatusCode();

        var data = await response.Content.ReadAsByteArrayAsync(ct);
        var type = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return new MediaFile(data, type);
      },
      endpoint,
      ct
    );

  /// <summary>
  /// Performs a GET request and returns true if successful.
  /// </summary>
  /// <param name="endpoint">Endpoint for request.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>True if successful, otherwise false.</returns>
  private Task<bool> DoGetCommandAsync(string endpoint, CancellationToken ct)
  {
    var uri = new Uri(endpoint, UriKind.Relative);
    return TryRequestAsync(
      async () =>
      {
        using var response = await http.GetAsync(uri, ct);
        response.EnsureSuccessStatusCode();
        return true;
      },
      endpoint,
      ct
    );
  }

  /// <summary>
  /// Wrapper for handling exceptions when making API requests.
  /// </summary>
  /// <typeparam name="TResult">Data type after JSON deserialization.</typeparam>
  /// <param name="request">API request delegate to run.</param>
  /// <param name="endpoint">API endpoint relative to base address.</param>
  /// <param name="ct">Cancellation token.</param>
  /// <returns>Response deserialized to <see cref="TResult"/> or <c>default</c> if it failed.</returns>
  private async Task<TResult?> TryRequestAsync<TResult>(
    Func<Task<TResult?>> request,
    string endpoint,
    CancellationToken ct
  )
  {
    try
    {
      return await request();
    }
    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
    {
      return default;
    }
    catch (HttpRequestException ex)
    {
      LogUnreachable(ex, endpoint);
      return default;
    }
    catch (JsonException ex)
    {
      LogDeserializeFailed(ex, endpoint);
      return default;
    }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    {
      LogTimeout(endpoint);
      return default;
    }
  }

  [LoggerMessage(Level = LogLevel.Error, Message = "API unreachable: {Endpoint}")]
  private partial void LogUnreachable(Exception ex, string endpoint);

  [LoggerMessage(Level = LogLevel.Warning, Message = "API timed-out: {Endpoint}")]
  private partial void LogTimeout(string endpoint);

  [LoggerMessage(Level = LogLevel.Warning, Message = "Could not parse API response: {Endpoint}")]
  private partial void LogDeserializeFailed(Exception ex, string endpoint);
}
