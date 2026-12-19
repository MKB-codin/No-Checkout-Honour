using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HonourSelfCheckoutServer.Services;

namespace SelfCheckoutServer.Tests.Fakes
{
    /// <summary>
    /// Test double for <see cref="IGeocodingService"/>: fixed coordinates for known
    /// addresses, null for anything else. Never makes a network call.
    /// </summary>
    public sealed class FakeGeocodingService : IGeocodingService
    {
        public static readonly IReadOnlyDictionary<string, GeoPoint> KnownAddresses =
            new Dictionary<string, GeoPoint>(StringComparer.OrdinalIgnoreCase)
            {
                ["Great Russell St, Bloomsbury, London WC1B 3DG, UK"] = new(51.5194, -0.1270), // The British Museum
                ["Tower Bridge Rd, London SE1 2UP, UK"] = new(51.5055, -0.0754),               // Tower Bridge
                ["Westminster, London SW1A 1AA, UK"] = new(51.5014, -0.1419),                  // Buckingham Palace
            };

        private readonly ConcurrentQueue<string> _requests = new();

        /// <summary>Addresses this fake was asked to geocode, in order.</summary>
        public IReadOnlyCollection<string> Requests => _requests;

        public Task<GeoPoint?> GetCoordinatesAsync(string address, CancellationToken cancellationToken = default)
        {
            _requests.Enqueue(address);
            return Task.FromResult<GeoPoint?>(
                KnownAddresses.TryGetValue(address, out var point) ? point : null);
        }
    }
}
