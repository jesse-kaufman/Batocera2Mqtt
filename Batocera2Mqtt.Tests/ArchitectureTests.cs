using Batocera2Mqtt.Daemon;
using Batocera2Mqtt.Daemon.EmulationStation;
using NetArchTest.Rules;

namespace Batocera2Mqtt.Tests;

public class UnitTest1
{
  [Fact]
  public void Daemon_does_not_depend_on_features()
  {
    var features = typeof(IFeature)
      .Assembly.GetTypes()
      .Where(t => t.IsClass && !t.IsAbstract && typeof(IFeature).IsAssignableFrom(t))
      .ToList();

    var result = Types
      .InAssembly(typeof(EmulationStationApiClient).Assembly)
      .That()
      .ResideInNamespace("Batocera2Mqtt.Daemon")
      .ShouldNot()
      .HaveDependencyOn("Batocera2Mqtt.Features")
      .GetResult();

    Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
  }
}
