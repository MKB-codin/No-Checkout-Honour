using System;
using System.Linq;
using System.Security.Cryptography;
using HonourSelfCheckoutServer.Configuration;
using HonourSelfCheckoutServer.Data;
using HonourSelfCheckoutServer.Models;
using HonourSelfCheckoutServer.Helpers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using HonourSelfCheckoutServer.Services;
using SelfCheckoutServer.Tests.Fakes;
using Microsoft.AspNetCore.TestHost;

namespace SelfCheckoutServer.Tests.Factories
{
    public class CustomWebApplicationFactory<TStartup> : WebApplicationFactory<TStartup>
         where TStartup : class
    {
        // Secrets for the tests come from environment variables (CI: GitHub secrets,
        // e.g. Stripe__SecretKey) or, locally, from the server's user-secrets store.
        // Environment variables win, matching the server's own precedence.
        private static readonly IConfiguration TestSecrets = new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        // The in-memory test database is created fresh for each run, so no real AES
        // key is needed: use Encryption__AesKey if it is set, otherwise a throwaway one.
        private readonly string _aesKey =
            string.IsNullOrWhiteSpace(TestSecrets["Encryption:AesKey"])
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                : TestSecrets["Encryption:AesKey"]!;

        /// <summary>The fake geocoder the app uses in tests.</summary>
        public FakeGeocodingService Geocoding { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {

            builder.UseEnvironment("Testing");
            System.Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");

            builder.UseSetting("Encryption:AesKey", _aesKey);
            // The Testing environment does not load user-secrets itself, so pass the
            // Stripe key through. No Google key: geocoding is faked (see below).
            var stripeSecretKey = TestSecrets["Stripe:SecretKey"];
            if (!string.IsNullOrWhiteSpace(stripeSecretKey))
                builder.UseSetting("Stripe:SecretKey", stripeSecretKey);


            builder.ConfigureTestServices(services =>
            {
                // Never call Google from tests: replace the real geocoder with a fake.
                services.RemoveAll<IGeocodingService>();
                services.AddSingleton(Geocoding);
                services.AddSingleton<IGeocodingService>(Geocoding);

                var dbContextOptionsDescriptors = services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<DatabaseContext>))
                    .ToList();
                foreach (var descriptor in dbContextOptionsDescriptors)
                {
                    services.Remove(descriptor);
                }


                services.AddDbContext<DatabaseContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDatabase");
                });

                // Build the service provider.
                var sp = services.BuildServiceProvider();
                using (var scope = sp.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

                    db.Database.EnsureDeleted();
                    db.Database.EnsureCreated();
                    SeedTestData(db);
                }
            });
        }

        private void SeedTestData(DatabaseContext db)
        {
            var store = new Store
            {
                StoreName = "Test Store",
                Location = "123 Test Street"
            };
            db.Stores.Add(store);
            db.SaveChanges(); 

            var product = new Product
            {
                ProductName = "Test Product",
                BarcodeId = "1111111111111"
            };
            db.Products.Add(product);
            db.SaveChanges(); 

            var storeProduct = new StoreProduct
            {
                StoreId = store.StoreId,
                ProductId = product.ProductId,
                Price = 9.99m
            };
            db.StoreProducts.Add(storeProduct);

            string email = "testuser@example.com";
            string hashedPassword = HashHelper.Hash("TestPassword123");
            var encryption = new AesEncryptionService(Options.Create(new EncryptionOptions { AesKey = _aesKey }));

            var user = new User
            {
                Name = encryption.Encrypt("Test User"),
                Email = encryption.Encrypt(email),
                Phone = encryption.Encrypt("1234567890"),
                Password = hashedPassword,
                HashedEmail = HashHelper.Hash(email)
            };

            db.Users.Add(user);
            db.SaveChanges(); 
        }
    }
}