using Batocera2Mqtt.Common.Models;

namespace Batocera2Mqtt.Daemon.Commands;

public sealed partial class CommandDispatcher(
  IEnumerable<IFeature> features,
  ILogger<CommandDispatcher> logger
)
{
  /// <summary>
  /// Maps command payload strings to the corresponding BatoceraCommand values.
  /// </summary>
  private static readonly Dictionary<string, BatoceraCommand> NameMap = new()
  {
    // Power feature
    ["shutdown"] = BatoceraCommand.Shutdown,
    ["reboot"] = BatoceraCommand.Reboot,
    // Current game feature
    ["quit"] = BatoceraCommand.Quit,
    // Remote feature (payload "input:<name>")
    ["input"] = BatoceraCommand.Input,
  };

  /// <summary>
  /// Handles incoming commands from Home Assistant and dispatches the associated
  /// feature's command handler using the mapping above.
  /// </summary>
  /// <param name="rawName">Raw command payload: a command name, optionally followed by
  /// <c>:</c> and an argument (e.g. <c>input:down</c>).</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task DispatchAsync(string rawName, CancellationToken ct)
  {
    var (name, argument) = Split(rawName);
    if (!NameMap.TryGetValue(name, out var command))
    {
      LogUnhandledCommand(rawName);
      return;
    }

    foreach (var f in features.Where(f => f.Commands.Contains(command)))
      await f.HandleCommandAsync(command, argument, ct);
  }

  /// <summary>
  /// Splits a command payload into its name and argument at the first <c>:</c>.
  /// </summary>
  /// <param name="payload">Command payload.</param>
  /// <returns>Command name, and the argument or null when there is none.</returns>
  internal static (string Name, string? Argument) Split(string payload)
  {
    var colon = payload.IndexOf(':', StringComparison.Ordinal);
    return colon < 0 ? (payload, null) : (payload[..colon], payload[(colon + 1)..]);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Unhandled command: {CommandName}")]
  private partial void LogUnhandledCommand(string commandName);
}
