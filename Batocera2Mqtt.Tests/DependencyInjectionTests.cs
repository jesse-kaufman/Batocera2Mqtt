using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.Options;
using Batocera2Mqtt.Features;
using Batocera2Mqtt.Features.CurrentGame;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Batocera2Mqtt.Tests;

public class DependencyInjectionTests
{
  /// <summary>
  /// Builds the container with <c>ValidateOnBuild</c>, which checks that every
  /// registered service's constructor dependencies can be resolved (without
  /// constructing anything). Mirrors the registrations in Program.cs.
  /// </summary>
  [Fact]
  public void All_services_can_be_resolved()
  {
    var services = new ServiceCollection()
      .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
      .AddLogging()
      .AddSingleton(sp => new SystemCatalog(
        sp.GetRequiredService<AppOptions>().GameSystemsFile,
        sp.GetRequiredService<ILogger<SystemCatalog>>()
      ))
      .AddDaemon()
      .AddFeatures();

    using var provider = services.BuildServiceProvider(
      new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
    );
  }
}
