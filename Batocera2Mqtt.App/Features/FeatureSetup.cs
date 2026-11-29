using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.State;
using Batocera2Mqtt.Features.Achievements;
using Batocera2Mqtt.Features.CurrentGame;
using Batocera2Mqtt.Features.GameControllers;
using Batocera2Mqtt.Features.Power;
using Batocera2Mqtt.Features.Remote;
using Batocera2Mqtt.Features.Screensaver;
using Batocera2Mqtt.Features.Settings;
using Batocera2Mqtt.Features.SystemState;
using Batocera2Mqtt.Features.SystemStats;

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
      .AddSingleton<IFeature, RemoteFeature>()
      .AddSingleton<IFeature, ScreensaverFeature>()
      .AddSingleton<IFeature, SettingsFeature>()
      .AddSingleton<IFeature, SystemStatsFeature>()
      .AddSingleton(_ => new SystemStatsReader("/sys", "/proc", "/userdata"))
      .AddHostedService<SystemStatsWorker>()
      .AddHostedService<ScreenshotWorker>()
      .AddSingleton<GameControllerNameResolver>()
      .AddSingleton<AchievementsEventHandlers>()
      .AddSingleton<CurrentGameEventHandlers>()
      .AddSingleton<GameControllerEventHandlers>()
      .AddSingleton<PowerEventHandlers>()
      .AddSingleton<ScreensaverEventHandlers>()
      .AddSingleton<SettingsEventHandlers>()
      .AddSingleton<StatePublisher>()
      .AddSingleton<ScreensaverMarker>()
      .AddSingleton<Device>();
}
