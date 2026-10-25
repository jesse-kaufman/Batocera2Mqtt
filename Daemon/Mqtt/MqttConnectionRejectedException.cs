using MQTTnet;

namespace Batocera2Mqtt.Daemon.Mqtt;

/// <summary>
/// Thrown when the broker refuses a connection, for example because the
/// credentials are wrong. MQTTnet reports this as a result code rather than an
/// exception, so it is raised here to stop a rejected connection being treated
/// as a successful one.
/// </summary>
public sealed class MqttConnectionRejectedException : Exception
{
  public MqttConnectionRejectedException() { }

  public MqttConnectionRejectedException(string message)
    : base(message) { }

  public MqttConnectionRejectedException(string message, Exception innerException)
    : base(message, innerException) { }

  public MqttConnectionRejectedException(string host, MqttClientConnectResultCode resultCode)
    : base($"MQTT broker {host} rejected the connection: {resultCode}")
  {
    Host = host;
    ResultCode = resultCode;
  }

  /// <summary>
  /// Host that refused the connection.
  /// </summary>
  public string? Host { get; }

  /// <summary>
  /// Reason the broker gave for refusing.
  /// </summary>
  public MqttClientConnectResultCode ResultCode { get; }
}
