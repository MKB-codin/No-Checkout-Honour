using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HonourSelfCheckoutServer.Configuration;
using HonourSelfCheckoutServer.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace SelfCheckoutServer.Tests
{
    /// <summary>
    /// Unit tests for the real Google geocoder. HTTP is stubbed, so these never
    /// touch the network.
    /// </summary>
    public class GoogleGeocodingServiceTests
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;
            public List<Uri> Requests { get; } = new();

            public StubHandler(HttpStatusCode status, string body)
            {
                _status = status;
                _body = body;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.RequestUri!);
                return Task.FromResult(new HttpResponseMessage(_status)
                {
                    Content = new StringContent(_body, Encoding.UTF8, "application/json")
                });
            }
        }

        private static GoogleGeocodingService Create(StubHandler handler, string apiKey) =>
            new GoogleGeocodingService(
                new HttpClient(handler),
                Options.Create(new GoogleMapsOptions { GeocodingApiKey = apiKey }),
                NullLogger<GoogleGeocodingService>.Instance);

        [Fact]
        public async Task ReturnsCoordinates_FromOkResponse()
        {
            var handler = new StubHandler(HttpStatusCode.OK,
                "{\"status\":\"OK\",\"results\":[{\"geometry\":{\"location\":{\"lat\":51.5014,\"lng\":-0.1419}}}]}");

            var point = await Create(handler, "test-key").GetCoordinatesAsync("Westminster, London SW1A 1AA, UK");

            Assert.Equal(new GeoPoint(51.5014, -0.1419), point);
            var uri = Assert.Single(handler.Requests);
            Assert.StartsWith(GoogleGeocodingService.GeocodingApiUrl, uri.GetLeftPart(UriPartial.Path));
            Assert.Contains("key=test-key", uri.Query);
        }

        [Fact]
        public async Task ReturnsNull_WhenApiDeniesRequest()
        {
            var handler = new StubHandler(HttpStatusCode.OK,
                "{\"status\":\"REQUEST_DENIED\",\"error_message\":\"You must enable Billing\",\"results\":[]}");

            Assert.Null(await Create(handler, "test-key").GetCoordinatesAsync("anywhere"));
        }

        [Fact]
        public async Task ReturnsNull_OnHttpError()
        {
            var handler = new StubHandler(HttpStatusCode.InternalServerError, "");

            Assert.Null(await Create(handler, "test-key").GetCoordinatesAsync("anywhere"));
        }

        [Fact]
        public async Task MakesNoRequest_WhenApiKeyIsMissing()
        {
            var handler = new StubHandler(HttpStatusCode.OK, "{}");

            Assert.Null(await Create(handler, "").GetCoordinatesAsync("anywhere"));
            Assert.Empty(handler.Requests);
        }
    }
}
