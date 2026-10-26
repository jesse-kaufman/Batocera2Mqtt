namespace Batocera2Mqtt.Daemon.Discovery;

public interface IDiscovery
{
  public static abstract string Component { get; } // "sensor", "button", "binary_sensor", ...
}
