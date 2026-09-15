using Batocera2Mqtt.Features.Controllers;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.SystemState;

namespace Batocera2Mqtt.Features;

public static class FeatureSetup
{
  /// <summary>
  /// Registers features in service collection.
  /// </summary>
  /// <param name="services">Service collection.</param>
  public static IServiceCollection AddFeatures(this IServiceCollection services) =>
    services
      .AddSingleton<IFeature, AchievementsFeature>()
      .AddSingleton<IFeature, ControllersFeature>()
      .AddSingleton<IFeature, CurrentGameFeature>()
      .AddSingleton<IFeature, SystemStateFeature>()
      .AddSingleton<IFeature, PowerFeature>()
      .AddSingleton<IFeature, ScreensaverFeature>()
      .AddSingleton<IFeature, SettingsFeature>()
      .AddSingleton<ControllerNameResolver>()
      .AddSingleton<GameInfo>()
      .AddSingleton<ImageHelpers>()
      .AddSingleton<Device>();
}
