using Batocera2Mqtt.Common;
using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features;

public sealed class ScreensaverFeature(DeviceIdentity deviceIdentity, Device deviceState) : IFeature
{
  /// <inheritdoc />
  public IReadOnlySet<BatoceraEvent> Handles { get; } =
    new HashSet<BatoceraEvent> { BatoceraEvent.ScreensaverStart, BatoceraEvent.ScreensaverStop };

  /// <inheritdoc />
  public IReadOnlyList<ButtonDefinition> Buttons { get; } = [];

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    Entity.Create(
      "screensaver",
      new DiscoverySensor
      {
        Name = "Screensaver",
        Icon = "mdi:controller",
        StateTopic = deviceIdentity.StateTopic,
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
    deviceState.UpdateAsync(DeviceState.Screensaver, a => a with { Screensaver = true }, ct);

  /// <summary>
  /// Handles <c>screensaver-stop</c> event. Sets device state to "idle" and updates device attribute.
  /// </summary>
  /// <param name="ct">Cancellation token.</param>
  private Task HandleScreensaverStopAsync(CancellationToken ct) =>
    deviceState.UpdateAsync(DeviceState.Idle, a => a with { Screensaver = true }, ct);
}
