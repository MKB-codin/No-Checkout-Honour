using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HonourSelfCheckoutServer.Data;
using HonourSelfCheckoutServer.Models;
using HonourSelfCheckoutServer.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Device.Location;

namespace HonourSelfCheckoutServer.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StoresController : ControllerBase
    {
        private readonly DatabaseContext _databaseContext;
        private readonly IGeocodingService _geocodingService;

        public StoresController(DatabaseContext databaseContext, IGeocodingService geocodingService)
        {
            _databaseContext = databaseContext;
            _geocodingService = geocodingService;
        }

        [HttpGet("GetAllStores")]
        public async Task<IActionResult> GetAllStores()
        {
            try
            {
                var stores = await _databaseContext.Stores.ToListAsync();
                return Ok(stores);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "An error occurred while retrieving stores.", Error = ex.Message });
            }
        }

        // Returns the 3 nearest stores based on user's latitude and longitude.
        [HttpGet("GetNearestStores")]
        public async Task<IActionResult> GetNearestStores([FromQuery] double userLatitude, [FromQuery] double userLongitude)
        {
            try
            {
                // Fetch all stores from the database (each store has StoreId, StoreName, and Location)
                var stores = await _databaseContext.Stores.ToListAsync();

                List<StoreDTO> storeDTOs = new List<StoreDTO>();

                // For each store, get its latitude and longitude from the geocoding service.
                // As before, an address that cannot be geocoded falls back to (0, 0).
                foreach (var store in stores)
                {
                    var point = await _geocodingService.GetCoordinatesAsync(store.Location, HttpContext.RequestAborted);
                    storeDTOs.Add(new StoreDTO
                    {
                        StoreId = store.StoreId,
                        StoreName = store.StoreName,
                        Location = store.Location,
                        Latitude = point?.Latitude ?? 0,
                        Longitude = point?.Longitude ?? 0
                    });
                }

                // Compute distances from the user's location using GeoCoordinate
                var userCoordinate = new GeoCoordinate(userLatitude, userLongitude);
                var nearestStores = storeDTOs
                    .OrderBy(s => userCoordinate.GetDistanceTo(new GeoCoordinate(s.Latitude, s.Longitude)))
                    .Take(3)
                    .ToList();

                return Ok(nearestStores);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Error retrieving nearest stores", Error = ex.Message });
            }
        }
    }

}
