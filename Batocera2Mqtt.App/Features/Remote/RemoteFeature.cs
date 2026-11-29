using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Models;

namespace Batocera2Mqtt.Features.Remote;

/// <summary>
/// Sends controller inputs to EmulationStation from Home Assistant: buttons for
/// common inputs, and any valid input through an <c>input:&lt;name&gt;</c> command.
/// </summary>
/// <param name="deviceIdentity">Device identity information for the command topic.</param>
/// <param name="esClient">EmulationStation API client.</param>
/// <param name="logger">Logger instance.</param>
public sealed partial class RemoteFeature(
  DeviceConfig deviceIdentity,
  EmulationStationApiClient esClient,
  ILogger<RemoteFeature> logger
) : IFeature, IDisposable
{
  /// <summary>
  /// Input names from EmulationStation's controller mapping (<c>es_input.cfg</c>).
  /// Joysticks have only up and left; the opposite directions are negative values.
  /// </summary>
  internal static readonly IReadOnlySet<string> InputNames = new HashSet<string>(
    StringComparer.Ordinal
  )
  {
    "up",
    "down",
    "left",
    "right",
    "a",
    "b",
    "x",
    "y",
    "start",
    "select",
    "hotkey",
    "pageup",
    "pagedown",
    "l2",
    "r2",
    "l3",
    "r3",
    "joystick1up",
    "joystick1left",
    "joystick2up",
    "joystick2left",
  };

  /// <summary>
  /// Serializes inputs, so quick presses reach EmulationStation in order.
  /// </summary>
  private readonly SemaphoreSlim _gate = new(1, 1);

  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> HandledEvents { get; } = new HashSet<BatoceraEvent>();

  /// <inheritdoc />
  public IReadOnlySet<BatoceraCommand> Commands { get; } =
    new HashSet<BatoceraCommand> { BatoceraCommand.Input };

  /// <inheritdoc />
  public Task HandleEventAsync(
    BatoceraEvent type,
    string[] data,
    CancellationToken stoppingToken
  ) => Task.CompletedTask;

  /// <inheritdoc />
  public async Task HandleCommandAsync(
    BatoceraCommand command,
    string? argument,
    CancellationToken stoppingToken
  )
  {
    if (argument is null || !InputNames.Contains(argument))
    {
      LogInvalidInput(argument ?? "");
      return;
    }

    LogInputReceived(argument);
    await _gate.WaitAsync(stoppingToken);
    try
    {
      await esClient.SendInputAsync(argument, stoppingToken);
    }
    finally
    {
      _gate.Release();
    }
  }

  /// <inheritdoc />
  public void Dispose() => _gate.Dispose();

  [LoggerMessage(Level = LogLevel.Information, Message = "Input received: {Input}")]
  private partial void LogInputReceived(string input);

  [LoggerMessage(Level = LogLevel.Warning, Message = "Unknown input: {Input}")]
  private partial void LogInvalidInput(string input);
}
