using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;

namespace Batocera2Mqtt.Features.CurrentGame;

/// <inheritdoc />
public sealed partial class CurrentGameFeature
{
  /// <inheritdoc/>
  public IReadOnlyList<IEntityDefinition> Entities { get; } =
  [
    //
    // --- Sensors ---
    //

    //
    // Current game title (sensor)
    //
    Entity.Create(
      "current_game_title",
      new DiscoverySensor
      {
        Name = "Current game title",
        Icon = "mdi:controller",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate = "{{ value_json.attributes.current_game | default('No game selected') }}",
      }
    ),
    //
    // Current game cover (image)
    //
    Entity.Create(
      "current_game_cover",
      new DiscoveryImage
      {
        Name = "Current game cover",
        Icon = "mdi:image",
        ImageTopic = deviceIdentity.CurrentGameImageTopic,
      }
    ),
    //
    // Selected game cover (image)
    //
    Entity.Create(
      "selected_game_cover",
      new DiscoveryImage
      {
        Name = "Selected game cover",
        Icon = "mdi:image",
        ImageTopic = deviceIdentity.SelectedGameImageTopic,
        // Still published (debounced), but the card shows the platform logo while
        // browsing, so most setups don't need it.
        EnabledByDefault = false,
      }
    ),
    //
    // Selected platform logo (image)
    //
    Entity.Create(
      "selected_platform_logo",
      new DiscoveryImage
      {
        Name = "Selected platform logo",
        Icon = "mdi:image",
        ImageTopic = deviceIdentity.SelectedPlatformLogoTopic,
      }
    ),
    //
    // Game backdrop (image): fan art, screenshot or title screen of the game being shown
    //
    Entity.Create(
      "game_backdrop",
      new DiscoveryImage
      {
        Name = "Game backdrop",
        Icon = "mdi:image-area",
        ImageTopic = deviceIdentity.GameBackdropTopic,
      }
    ),
    //
    // Screenshot of the running game (image)
    //
    Entity.Create(
      "screenshot",
      new DiscoveryImage
      {
        Name = "Screenshot",
        Icon = "mdi:monitor-screenshot",
        ImageTopic = deviceIdentity.ScreenshotImageTopic,
      }
    ),
    //
    // Selected platform name (sensor)
    //
    Entity.Create(
      "selected_platform",
      new DiscoverySensor
      {
        Name = "Selected platform",
        Icon = "mdi:gamepad-variant",
        StateTopic = deviceIdentity.StateTopic,
        ValueTemplate =
          "{{ value_json.attributes.platform_name | default('No platform selected') }}",
      }
    ),
    //
    // --- Commands ---
    //

    //
    // Quit (button)
    //
    Entity.Create(
      "quit",
      new DiscoveryButton
      {
        Name = "Quit game",
        Icon = "mdi:close",
        CommandTopic = deviceIdentity.CommandTopic,
        PayloadPress = "quit",
      }
    ),
  ];
}
