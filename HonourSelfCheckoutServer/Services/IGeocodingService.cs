namespace HonourSelfCheckoutServer.Services
{
    /// <summary>Turns a postal address into coordinates.</summary>
    public interface IGeocodingService
    {
        /// <summary>
        /// Returns the coordinates for <paramref name="address"/>, or null if the
        /// address could not be geocoded (unknown address, no API key, API error).
        /// </summary>
        Task<GeoPoint?> GetCoordinatesAsync(string address, CancellationToken cancellationToken = default);
    }

    public readonly record struct GeoPoint(double Latitude, double Longitude);
}
