using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Features.Device;
using Batocera2Mqtt.Features.Device.Models;

namespace Batocera2Mqtt.Features.Screensaver;

public sealed class ScreensaverFeature(DeviceState deviceState) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.ScreensaverStart, BatoceraEvent.ScreensaverStop };

  /// <inheritdoc/>
  public IReadOnlyList<SensorDefinition> Sensors { get; } =
  [
    new SensorDefinition(
      "screensaver",
      new SensorDiscovery
      {
        Name = "Screensaver",
        Icon = "mdi:controller",
        ValueTemplate = "{{ value_json.attributes.screensaver | default('none') }}",
      }
    ),
  ];

  /// <inheritdoc />
  public Task HandleEventAsync(BatoceraEvent type, string[] args, CancellationToken ct) =>
    type switch
    {
      BatoceraEvent.ScreensaverStart => HandleScreensaverStartAsync(args, ct),
      BatoceraEvent.ScreensaverStop => HandleScreensaverStopAsync(ct),
      _ => Task.CompletedTask,
    };

  // --- Event Handlers ---

  /// <summary>
  /// Handles <c>screensaver-start</c> event. Sets device status to "screensaver"
  /// and sets <c>screensaver_running</c> attribute.
  /// </summary>
  /// <param name="_">Ignored</param>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleScreensaverStartAsync(string[] _, CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Screensaver, a => a with { Screensaver = true }, ct);

  /// <summary>
  /// Handles <c>screensaver-stop</c> event. Sets device state to "idle" and updates device attribute.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleScreensaverStopAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceStatus.Idle, a => a with { Screensaver = true }, ct);
}
