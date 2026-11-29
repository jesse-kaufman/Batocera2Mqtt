using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features.Remote;

public sealed partial class RemoteFeature
{
  /// <summary>
  /// Inputs that get a button: ID suffix, name and icon. Others can be sent with
  /// an <c>input:&lt;name&gt;</c> command. With ES's default button layout, B is
  /// confirm and A is back.
  /// </summary>
  private static readonly (string Input, string Name, string Icon)[] Buttons =
  [
    ("up", "D-pad Up", "mdi:arrow-up-bold"),
    ("down", "D-pad Down", "mdi:arrow-down-bold"),
    ("left", "D-pad Left", "mdi:arrow-left-bold"),
    ("right", "D-pad Right", "mdi:arrow-right-bold"),
    ("a", "A", "mdi:alpha-a-circle"),
    ("b", "B", "mdi:alpha-b-circle"),
    ("x", "X", "mdi:alpha-x-circle"),
    ("y", "Y", "mdi:alpha-y-circle"),
    ("start", "Start", "mdi:menu"),
    ("select", "Select", "mdi:dots-horizontal"),
    ("pageup", "Page up (L1)", "mdi:chevron-double-up"),
    ("pagedown", "Page down (R1)", "mdi:chevron-double-down"),
  ];

  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    .. Buttons.Select(b =>
      Entity.Create(
        $"input_{b.Input}",
        new DiscoveryButton
        {
          Name = $"Input {b.Name}",
          Icon = b.Icon,
          CommandTopic = deviceIdentity.CommandTopic,
          PayloadPress = $"input:{b.Input}",
        }
      )
    ),
  ];
}
