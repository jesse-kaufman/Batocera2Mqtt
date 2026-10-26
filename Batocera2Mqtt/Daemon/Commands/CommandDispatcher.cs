using Batocera2Mqtt.Common.Models;
using Batocera2Mqtt.Features;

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
  };

  /// <summary>
  /// Handles incoming commands from Home Assistant and dispatches the associated
  /// feature's command handler using the mapping above.
  /// </summary>
  /// <param name="rawName">Raw command payload.</param>
  /// <param name="ct">Cancellation token.</param>
  public async Task DispatchAsync(string rawName, CancellationToken ct)
  {
    if (!NameMap.TryGetValue(rawName, out var command))
    {
      LogUnhandledCommand(rawName);
      return;
    }

    foreach (var f in features.Where(f => f.Commands.Contains(command)))
      await f.HandleCommandAsync(command, ct);
  }

  [LoggerMessage(Level = LogLevel.Information, Message = "Unhandled command: {CommandName}")]
  private partial void LogUnhandledCommand(string commandName);
}
