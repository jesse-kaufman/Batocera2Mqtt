using Batocera2Mqtt.Daemon.Discovery;
using Batocera2Mqtt.Daemon.Discovery.Models;
using Batocera2Mqtt.Daemon.Host;
using Batocera2Mqtt.Daemon.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Batocera2Mqtt.Tests.Discovery;

public sealed class DiscoveryIdentityTests
{
  private static readonly DeviceConfig Identity = new(
    new DiscoveryOptions
    {
      Prefix = "homeassistant",
      DeviceId = "Batocera",
      DeviceName = "Batocera",
    },
    new HostInfo(NullLogger<HostInfo>.Instance)
  );

  [Fact]
  public void WithIdentity_sets_default_entity_id_from_device_and_entity()
  {
    var payload = new DiscoverySensor { Name = "CPU load" }.WithIdentity(
      Identity,
      "cpu_load",
      DiscoverySensor.Component
    );

    Assert.Equal("sensor.batocera_cpu_load", payload.DefaultEntityId);
    Assert.Equal("batocera_cpu_load", payload.UniqueId);
  }

  [Fact]
  public void WithIdentity_names_main_entity_after_device()
  {
    var payload = new DiscoverySensor { Name = null }.WithIdentity(
      Identity,
      "state",
      DiscoverySensor.Component
    );

    Assert.Equal("sensor.batocera", payload.DefaultEntityId);
  }

  [Fact]
  public void WithIdentity_uses_component_domain()
  {
    var payload = new DiscoveryButton
    {
      Name = "Reboot",
      CommandTopic = "cmd",
      PayloadPress = "reboot",
    }.WithIdentity(Identity, "reboot", DiscoveryButton.Component);

    Assert.Equal("button.batocera_reboot", payload.DefaultEntityId);
  }
}
