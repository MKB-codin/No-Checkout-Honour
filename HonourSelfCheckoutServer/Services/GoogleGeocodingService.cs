using System.Text.Json;
using HonourSelfCheckoutServer.Configuration;
using Microsoft.Extensions.Options;

namespace HonourSelfCheckoutServer.Services
{
    /// <summary>
    /// Geocoding through the Google Geocoding API, using GoogleMaps:GeocodingApiKey.
    /// When no key is configured it makes no request and returns null.
    /// </summary>
    public sealed class GoogleGeocodingService : IGeocodingService
    {
        public const string GeocodingApiUrl = "https://maps.googleapis.com/maps/api/geocode/json";

        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly ILogger<GoogleGeocodingService> _logger;

        public GoogleGeocodingService(HttpClient httpClient, IOptions<GoogleMapsOptions> options, ILogger<GoogleGeocodingService> logger)
        {
            _httpClient = httpClient;
            _apiKey = options.Value.GeocodingApiKey;
            _logger = logger;
        }

        public async Task<GeoPoint?> GetCoordinatesAsync(string address, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                _logger.LogWarning("GoogleMaps:GeocodingApiKey is not set; cannot geocode store addresses.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(address))
                return null;

            try
            {
                // Never log this URL: it contains the API key.
                string url = $"{GeocodingApiUrl}?address={Uri.EscapeDataString(address)}&key={Uri.EscapeDataString(_apiKey)}";
                using var response = await _httpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Geocoding API returned HTTP {StatusCode}.", (int)response.StatusCode);
                    return null;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                var root = json.RootElement;

                string status = root.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "";
                if (status != "OK")
                {
                    string message = root.TryGetProperty("error_message", out var m) ? m.GetString() ?? "" : "";
                    _logger.LogWarning("Geocoding API status {Status}: {Message}", status, message);
                    return null;
                }

                if (!root.TryGetProperty("results", out var results)
                    || results.ValueKind != JsonValueKind.Array
                    || results.GetArrayLength() == 0
                    || !results[0].TryGetProperty("geometry", out var geometry)
                    || !geometry.TryGetProperty("location", out var location)
                    || !location.TryGetProperty("lat", out var lat)
                    || !location.TryGetProperty("lng", out var lng))
                {
                    _logger.LogWarning("Geocoding API response had no location data.");
                    return null;
                }

                return new GeoPoint(lat.GetDouble(), lng.GetDouble());
            }
            catch (Exception ex) when ((ex is HttpRequestException or JsonException or TaskCanceledException)
                                       && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Geocoding request failed.");
                return null;
            }
        }
    }
}
