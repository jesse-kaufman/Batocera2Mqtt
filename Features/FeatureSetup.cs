using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.GameControllers;
using Batocera2Mqtt.Features.SystemState;
using Batocera2Mqtt.Features.SystemState.Helpers;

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
      .AddSingleton<IFeature, GameControllersFeature>()
      .AddSingleton<IFeature, CurrentGameFeature>()
      .AddSingleton<IFeature, SystemStateFeature>()
      .AddSingleton<IFeature, PowerFeature>()
      .AddSingleton<IFeature, ScreensaverFeature>()
      .AddSingleton<IFeature, SettingsFeature>()
      .AddSingleton<GameControllerNameResolver>()
      .AddSingleton<GameInfo>()
      .AddSingleton<ImageHelpers>()
      .AddSingleton<StatePublisher>()
      .AddSingleton<ImagePublisher>()
      .AddSingleton<SvgConverter>()
      .AddSingleton<Device>();
}
