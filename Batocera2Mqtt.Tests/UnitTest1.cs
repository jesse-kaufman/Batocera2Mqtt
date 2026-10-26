namespace Batocera2Mqtt.Tests;

public class UnitTest1
{
  [Fact]
  public void Daemon_does_not_depend_on_features()
  {
    var result = Types
      .InAssembly(typeof(BatoceraApiClient).Assembly)
      .That()
      .ResideInNamespace("Batocera2Mqtt.Daemon")
      .ShouldNot()
      .HaveDependencyOnAny("Batocera2Mqtt.CurrentGame", "Batocera2Mqtt.Achievements")
      .GetResult();

    Assert.True(result.IsSuccessful);
  }
}
