using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
      .AddDaemon()
      .AddFeatures();

    using var provider = services.BuildServiceProvider(
      new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
    );
  }
}
