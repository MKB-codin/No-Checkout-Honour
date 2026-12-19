namespace HonourSelfCheckoutServer.Configuration
{
    /// <summary>Bound from the "GoogleMaps" configuration section.</summary>
    public sealed class GoogleMapsOptions
    {
        public const string SectionName = "GoogleMaps";

        /// <summary>
        /// Optional. Google Geocoding API key used by Stores/GetNearestStores.
        /// When empty, store coordinates fall back to (0, 0).
        /// </summary>
        public string GeocodingApiKey { get; set; } = string.Empty;
    }
}
