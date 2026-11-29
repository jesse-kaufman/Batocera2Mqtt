using System.Globalization;
using System.Xml.Linq;

namespace Batocera2Mqtt.Daemon.Images;

/// <summary>
/// Wraps an SVG in a fixed-size canvas with the artwork scaled to fit and centred,
/// so every logo has the same shape whatever its own proportions. Rendering
/// straight to the canvas size would pin artwork of a different shape to a
/// corner; wrapping does the centring before rsvg-convert runs.
/// </summary>
public static class SvgCanvas
{
  /// <summary>
  /// Builds an SVG of the given size containing the source artwork, centred.
  /// </summary>
  /// <param name="svgPath">Path to the source SVG.</param>
  /// <param name="width">Canvas width.</param>
  /// <param name="height">Canvas height.</param>
  /// <returns>SVG markup, or null when the source has no usable dimensions.</returns>
  public static string? Wrap(string svgPath, int width, int height)
  {
    var svg = XDocument.Load(svgPath).Root;
    if (svg is null)
      return null;

    var (artWidth, artHeight) = ReadDimensions(svg);
    if (artWidth <= 0 || artHeight <= 0)
      return null;

    // Fitting is done by sizing the canvas and letting preserveAspectRatio fit
    // the viewBox into it. An existing viewBox must be left alone: theme logos
    // often use a non-zero origin (snes.svg starts at -236,381), and replacing
    // it with "0 0 w h" moves the artwork off-canvas entirely.
    if (svg.Attribute("viewBox") is null)
      svg.SetAttributeValue("viewBox", $"0 0 {Format(artWidth)} {Format(artHeight)}");

    svg.SetAttributeValue("width", width);
    svg.SetAttributeValue("height", height);
    svg.SetAttributeValue("preserveAspectRatio", "xMidYMid meet");

    return svg.ToString(SaveOptions.DisableFormatting);
  }

  /// <summary>
  /// Formats a dimension for use in an SVG attribute.
  /// </summary>
  /// <param name="value">Value to format.</param>
  /// <returns>Culture-invariant representation.</returns>
  private static string Format(double value) =>
    value.ToString("0.######", CultureInfo.InvariantCulture);

  /// <summary>
  /// Reads the artwork's dimensions, preferring viewBox since width and height
  /// may carry units such as "48px" or be missing entirely.
  /// </summary>
  /// <param name="svg">Root SVG element.</param>
  /// <returns>Width and height in user units, or zeroes when unknown.</returns>
  private static (double Width, double Height) ReadDimensions(XElement svg)
  {
    var viewBox = (string?)svg.Attribute("viewBox");
    if (!string.IsNullOrWhiteSpace(viewBox))
    {
      var parts = viewBox.Split(
        [' ', ','],
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
      );

      if (
        parts.Length == 4
        && double.TryParse(parts[2], CultureInfo.InvariantCulture, out var vbWidth)
        && double.TryParse(parts[3], CultureInfo.InvariantCulture, out var vbHeight)
      )
        return (vbWidth, vbHeight);
    }

    return (
      ParseLength((string?)svg.Attribute("width")),
      ParseLength((string?)svg.Attribute("height"))
    );
  }

  /// <summary>
  /// Parses an SVG length, ignoring any unit suffix.
  /// </summary>
  /// <param name="value">Attribute value, such as "48" or "48px".</param>
  /// <returns>The numeric part, or zero when it cannot be read.</returns>
  private static double ParseLength(string? value)
  {
    if (string.IsNullOrWhiteSpace(value))
      return 0;

    var digits = value.AsSpan().TrimStart();
    var end = 0;
    while (end < digits.Length && (char.IsAsciiDigit(digits[end]) || digits[end] is '.' or '-'))
      end++;

    return double.TryParse(digits[..end], CultureInfo.InvariantCulture, out var parsed)
      ? parsed
      : 0;
  }
}
