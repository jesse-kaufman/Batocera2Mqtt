using System.Text.RegularExpressions;
using Batocera2Mqtt.Logging.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;

namespace Batocera2Mqtt.Logging;

public sealed partial class ColorConsoleFormatter : ConsoleFormatter, IDisposable
{
  private readonly IDisposable? _optionsReloadToken;
  private ConsoleFormatterOptions _options;

  // Base color configuration
  private readonly string _timestampColor = ColorConsoleConfig.TimestampColor;
  private readonly string _categoryColor = ColorConsoleConfig.CategoryColor;
  private readonly string _exceptionColor = ColorConsoleConfig.ExceptionColor;
  private readonly string _stackTraceColor = ColorConsoleConfig.StackTraceColor;
  private readonly string _reset = ColorConsoleConfig.Reset;

  public ColorConsoleFormatter(IOptionsMonitor<ConsoleFormatterOptions> options)
    : base("colored")
  {
    ArgumentNullException.ThrowIfNull(options);
    _options = options.CurrentValue;
    _optionsReloadToken = options.OnChange(updated => _options = updated);
  }

  /// <inheritdoc/>
  public override void Write<TState>(
    in LogEntry<TState> logEntry,
    IExternalScopeProvider? scopeProvider,
    TextWriter textWriter
  )
  {
    ArgumentNullException.ThrowIfNull(textWriter);
    var message = logEntry.Formatter?.Invoke(logEntry.State, logEntry.Exception);
    if (message is null)
      return;

    var (prefix, prefixColor, messageColor) = ColorConsoleConfig.GetConfig(logEntry.LogLevel);
    var timestamp = FormatTimestamp();
    var category = ShortenCategory(logEntry.Category);

    // Metadata
    textWriter.Write($"{_timestampColor}{timestamp}{_reset} ");
    textWriter.Write($"{prefixColor}{prefix}{_reset} ");
    textWriter.WriteLine($"{_categoryColor}{category}{_reset}");

    // Message
    textWriter.WriteLine($"{messageColor}- {message}{_reset}");

    if (logEntry.Exception is null)
      return;

    // Stack trace
    textWriter.WriteLine($"\n  {_stackTraceColor}Stack Trace:");
    textWriter.WriteLine($"    {_reset}{_exceptionColor}{logEntry.Exception}{_reset}\n");
  }

  /// <inheritdoc/>
  public void Dispose() => _optionsReloadToken?.Dispose();

  /// <summary>
  /// Shortens category so all parents only the capital letters.
  /// E.g.: <c>PeoplesIntranet.Common.Services.CacheService</c> becomes <c>PI.C.S.CacheService</c>.
  /// </summary>
  /// <param name="category">Category of error message.</param>
  private static string ShortenCategory(string category)
  {
    var parts = category.Split('.');
    if (parts.Length <= 1)
      return category;

    for (var i = 0; i < parts.Length - 1; i++)
      parts[i] = LowercaseLetters().Replace(parts[i], "");

    return string.Join('.', parts);
  }

  /// <summary>
  /// Returns generated regular expression matching lowercase letters.
  /// </summary>
  [GeneratedRegex("[a-z]")]
  private static partial Regex LowercaseLetters();

  /// <summary>
  /// Formats timestamp taking into account <c>_options.UseUtcTimestamp</c>.
  /// </summary>
  /// <returns>Time only portion of timestamp.</returns>
  private string FormatTimestamp() =>
    _options.UseUtcTimestamp
      ? DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.fff")
      : DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
}
