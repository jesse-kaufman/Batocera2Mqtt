using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.Power;

public sealed class PowerFeature(DeviceState deviceState) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.Shutdown, BatoceraEvent.Reboot };

  /// <inheritdoc/>
  public IReadOnlyList<SensorDefinition> Sensors { get; } = [];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.Shutdown => HandleShutdownAsync(args, ct),
      BatoceraEvent.Reboot => HandleRebootAsync(ct),
      _ => Task.CompletedTask,
    };

  private readonly DeviceAttributes _defaultAttributes = new()
  {
    Screensaver = false,
    CurrentGame = "None",
    ConnectedControllers = [],
    ControllerCount = 0,
    RomFilename = "",
    SystemId = "None",
    SystemName = "None",
  };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>shutdown</c> event. Sets device status to "shutdown"
  /// and sets additional attributes.
  /// </summary>
  /// <param name="_">Ignored</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleShutdownAsync(string[] _, CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Off, _ => _defaultAttributes, ct);

  /// <summary>
  /// Handles <c>reboot</c> event. Sets device state to "rebooting" and updates device attribute.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleRebootAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Rebooting, _ => _defaultAttributes, ct);
}
