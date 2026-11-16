using System.Net;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.EmulationStation.Models;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace Batocera2Mqtt.Tests.Images;

public class GameBackdropTests
{
  /// <summary>
  /// Returns a PNG for the media types listed in <c>available</c> and 404 for
  /// everything else, recording each request path.
  /// </summary>
  private sealed class StubHandler(params string[] available) : HttpMessageHandler
  {
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      var path = request.RequestUri!.AbsolutePath;
      Requests.Add(path);

      var mediaType = path[(path.LastIndexOf('/') + 1)..];
      if (!available.Contains(mediaType))
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));

      var content = new ByteArrayContent([1, 2, 3]);
      content.Headers.ContentType = new("image/png");
      return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }
  }

  private static ImageHelpers CreateHelpers(
    StubHandler handler,
    string backdropMediaTypes = "FanArt,Image,TitleShot"
  )
  {
    var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:1234/") };
    var api = new EmulationStationApiClient(http, NullLogger<EmulationStationApiClient>.Instance);
    var options = new AppOptions
    {
      CoverCacheDirectory = Path.Combine(Path.GetTempPath(), $"b2m-covers-{Guid.NewGuid():N}"),
      BackdropMediaTypes = backdropMediaTypes,
    };
    return new ImageHelpers(
      options,
      api,
      new SvgConverter(NullLogger<SvgConverter>.Instance),
      new CoverResizer(options, NullLogger<CoverResizer>.Instance),
      NullLogger<ImageHelpers>.Instance
    );
  }

  [Theory]
  [InlineData(new[] { "fanart", "image", "titleshot" }, "fanart", "fanart", 1)]
  [InlineData(new[] { "image", "titleshot" }, "image", "screenshot", 2)]
  [InlineData(new[] { "titleshot" }, "titleshot", "titleshot", 3)]
  public async Task Returns_first_available_backdrop_in_fallback_order(
    string[] available,
    string expectedMedia,
    string expectedSource,
    int expectedRequests
  )
  {
    var handler = new StubHandler(available);

    var backdrop = await CreateHelpers(handler).GetGameBackdropAsync("ps4", "abc", default);

    Assert.NotNull(backdrop);
    Assert.Equal(expectedSource, backdrop.Source);
    Assert.Equal(expectedRequests, handler.Requests.Count);
    Assert.Equal($"/systems/ps4/games/abc/media/{expectedMedia}", handler.Requests[^1]);
  }

  [Fact]
  public async Task Returns_null_when_no_backdrop_exists()
  {
    var handler = new StubHandler("boxart");

    var backdrop = await CreateHelpers(handler).GetGameBackdropAsync("ps4", "abc", default);

    Assert.Null(backdrop);
    Assert.Equal(
      [
        "/systems/ps4/games/abc/media/fanart",
        "/systems/ps4/games/abc/media/image",
        "/systems/ps4/games/abc/media/titleshot",
      ],
      handler.Requests
    );
  }

  [Fact]
  public async Task Uses_configured_order_and_skips_unknown_types()
  {
    var handler = new StubHandler("fanart", "titleshot");

    var backdrop = await CreateHelpers(handler, " titleshot, nonsense ,FANART")
      .GetGameBackdropAsync("ps4", "abc", default);

    Assert.NotNull(backdrop);
    Assert.Equal("titleshot", backdrop.Source);
    Assert.Equal(["/systems/ps4/games/abc/media/titleshot"], handler.Requests);
  }

  [Theory]
  [InlineData(GameMediaType.FanArt, "fanart")]
  [InlineData(GameMediaType.Image, "screenshot")]
  [InlineData(GameMediaType.TitleShot, "titleshot")]
  public void Names_backdrop_source_by_media_type(GameMediaType mediaType, string expected) =>
    Assert.Equal(expected, ImageHelpers.GetBackdropSource(mediaType));
}
