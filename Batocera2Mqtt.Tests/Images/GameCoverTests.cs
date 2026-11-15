using System.Net;
using Batocera2Mqtt.Daemon.EmulationStation;
using Batocera2Mqtt.Daemon.Images;
using Batocera2Mqtt.Daemon.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace Batocera2Mqtt.Tests.Images;

public class GameCoverTests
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

  private static ImageHelpers CreateHelpers(StubHandler handler)
  {
    var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:1234/") };
    var api = new EmulationStationApiClient(http, NullLogger<EmulationStationApiClient>.Instance);
    var options = new AppOptions
    {
      CoverCacheDirectory = Path.Combine(Path.GetTempPath(), $"b2m-covers-{Guid.NewGuid():N}"),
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
  [InlineData(new[] { "thumbnail", "image", "boxart" }, "thumbnail", 1)]
  [InlineData(new[] { "image", "boxart" }, "image", 2)]
  [InlineData(new[] { "boxart" }, "boxart", 3)]
  public async Task Returns_first_available_cover_in_fallback_order(
    string[] available,
    string expected,
    int expectedRequests
  )
  {
    var handler = new StubHandler(available);

    var cover = await CreateHelpers(handler).GetGameCoverAsync("ps4", "abc", default);

    Assert.NotNull(cover);
    Assert.Equal("image/png", cover.Mimetype);
    Assert.Equal(expectedRequests, handler.Requests.Count);
    Assert.Equal($"/systems/ps4/games/abc/media/{expected}", handler.Requests[^1]);
  }

  [Fact]
  public async Task Returns_null_when_no_cover_exists()
  {
    var handler = new StubHandler();

    var cover = await CreateHelpers(handler).GetGameCoverAsync("ps4", "abc", default);

    Assert.Null(cover);
    Assert.Equal(
      [
        "/systems/ps4/games/abc/media/thumbnail",
        "/systems/ps4/games/abc/media/image",
        "/systems/ps4/games/abc/media/boxart",
      ],
      handler.Requests
    );
  }
}
