using System.Diagnostics.CodeAnalysis;
using Batocera2Mqtt.Daemon.Commands;
using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Events;
using Batocera2Mqtt.Daemon.Host;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Models;
using Batocera2Mqtt.Daemon.Mqtt;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Daemon.Startup;
using Batocera2Mqtt.Daemon.State;
using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Daemon;

public static class DaemonSetup
{
  /// <summary>
  /// Sets up daemon with MQTT and validate app settings.
  /// </summary>
  /// <param name="services">Service collection.</param>
  /// <returns>Service collection.</returns>
  public static IServiceCollection AddDaemon(this IServiceCollection services)
  {
    services
      .AddHostedService<DiscoveryAnnouncementWorker>()
      .AddHostedService<MqttCommandListener>()
      .AddHostedService<StatePublisherWorker>()
      .AddHostedService<FifoEventListener>()
      .AddHostedService<StartupStateWorker>()
      .AddSingleton(sp => new MqttConnection(
        sp.GetRequiredService<ILogger<MqttConnection>>(),
        sp.GetRequiredService<MqttOptions>(),
        sp.GetRequiredService<DeviceConfig>().AvailabilityTopic
      ))
      .AddSingleton<EventDispatcher>()
      .AddSingleton<ImagePublisher>()
      .AddSingleton<CommandDispatcher>()
      .AddSingleton<CommandRunner>()
      .AddSingleton<DiscoveryPublisher>()
      .AddSingleton<DeviceConfig>()
      .AddSingleton<HostInfo>()
      .AddSingleton<ImageHelpers>()
      .AddSingleton<SvgConverter>()
      .AddSingleton<CoverResizer>()
      .AddSingleton<ScreenCapture>()
      .AddHttpClient<EmulationStationApiClient>(
        (sp, c) =>
        {
          var port = sp.GetRequiredService<IOptions<DiscoveryOptions>>().Value.WebApiPort;
          c.BaseAddress = new Uri($"http://localhost:{port}/");
          c.Timeout = TimeSpan.FromSeconds(3);
        }
      );

    // Setup AppSettings validators
    AddValidatedOptions<AppOptions, AppOptionsValidator>(
      services.AddOptions<AppOptions>().BindConfiguration(AppOptions.SectionName)
    );
    AddValidatedOptions<DiscoveryOptions, DiscoveryOptionsValidator>(
      services.AddOptions<DiscoveryOptions>().BindConfiguration(DiscoveryOptions.SectionName)
    );
    AddValidatedOptions<MqttOptions, MqttOptionsValidator>(
      services.AddOptions<MqttOptions>().BindConfiguration(MqttOptions.SectionName)
    );

    // Commands have no required values; an unset command is simply not run.
    services.AddOptions<CommandOptions>().BindConfiguration(CommandOptions.SectionName);
    services.AddSingleton(sp => sp.GetRequiredService<IOptions<CommandOptions>>().Value);

    /// <summary>
    /// Sets up validators for AppSettings sections without relying on reflection for typing.
    /// </summary>
    /// <param name="options">AppSettings section.</param>
    void AddValidatedOptions<
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TOptions,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator
    >(OptionsBuilder<TOptions> options)
      where TOptions : class
      where TValidator : class, IValidateOptions<TOptions>
    {
      services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
      options.ValidateOnStart();
      services.AddSingleton(sp => sp.GetRequiredService<IOptions<TOptions>>().Value);
    }

    return services;
  }
}
