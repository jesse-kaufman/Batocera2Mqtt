using Batocera2Mqtt.Daemon.Commands;

namespace Batocera2Mqtt.Tests.Commands;

public sealed class CommandDispatcherTests
{
  [Theory]
  [InlineData("quit", "quit", null)]
  [InlineData("input:down", "input", "down")]
  [InlineData("input:", "input", "")]
  [InlineData("input:a:b", "input", "a:b")]
  public void Split_separates_name_and_argument(string payload, string name, string? argument) =>
    Assert.Equal((name, argument), CommandDispatcher.Split(payload));
}
