using Microsoft.Extensions.Options;

namespace HonourSelfCheckoutServer.Configuration
{
    /// <summary>
    /// Registers the secret-bearing options and checks at startup that the
    /// required values are present, so the server fails fast with a clear message
    /// instead of failing later on the first request that needs them.
    /// </summary>
    public static class SecretsConfiguration
    {
        public const string ConnectionStringName = "DefaultConnection";

        public static IServiceCollection AddAppSecrets(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<StripeOptions>()
                .Bind(configuration.GetSection(StripeOptions.SectionName))
                .Validate(o => !string.IsNullOrWhiteSpace(o.SecretKey),
                    Missing("Stripe:SecretKey", "sk_test_..."))
                .Validate(o => string.IsNullOrWhiteSpace(o.SecretKey)
                               || o.SecretKey.StartsWith("sk_", StringComparison.Ordinal)
                               || o.SecretKey.StartsWith("rk_", StringComparison.Ordinal),
                    "Stripe:SecretKey must be a Stripe secret key (sk_...) or restricted key (rk_...), not a publishable key.")
                .ValidateOnStart();

            services.AddOptions<EncryptionOptions>()
                .Bind(configuration.GetSection(EncryptionOptions.SectionName))
                .Validate(o => !string.IsNullOrWhiteSpace(o.AesKey),
                    Missing("Encryption:AesKey", "<base64 key>"))
                .Validate(o => string.IsNullOrWhiteSpace(o.AesKey) || EncryptionOptions.TryDecodeKey(o.AesKey, out _),
                    "Encryption:AesKey must be Base64 that decodes to 16, 24 or 32 bytes. Generate one in PowerShell with: " +
                    "$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)")
                .ValidateOnStart();

            services.AddOptions<GoogleMapsOptions>()
                .Bind(configuration.GetSection(GoogleMapsOptions.SectionName));

            return services;
        }

        /// <summary>
        /// Throws one <see cref="InvalidOperationException"/> listing every missing or
        /// invalid required setting.
        /// </summary>
        public static void EnsureRequiredSecrets(this IServiceProvider services, IHostEnvironment environment)
        {
            var failures = new List<string>();
            Collect<StripeOptions>(services, failures);
            Collect<EncryptionOptions>(services, failures);

            // Tests use an in-memory database, so the SQL Server connection string is
            // only required outside the Testing environment.
            if (!environment.IsEnvironment("Testing"))
            {
                var configuration = services.GetRequiredService<IConfiguration>();
                if (string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName)))
                    failures.Add(Missing($"ConnectionStrings:{ConnectionStringName}", "Server=...;Database=NoCheckoutShopDb;..."));
            }

            if (failures.Count == 0)
                return;

            throw new InvalidOperationException(
                "The server cannot start because required configuration is missing or invalid:" + Environment.NewLine +
                string.Join(Environment.NewLine, failures.Select(f => "  - " + f)) + Environment.NewLine +
                "See the Configuration section of README.md.");
        }

        private static void Collect<T>(IServiceProvider services, List<string> failures) where T : class
        {
            try
            {
                _ = services.GetRequiredService<IOptions<T>>().Value;
            }
            catch (OptionsValidationException ex)
            {
                failures.AddRange(ex.Failures);
            }
        }

        private static string Missing(string key, string example) =>
            $"{key} is not set. For local development run: " +
            $"dotnet user-secrets set \"{key}\" \"{example}\" --project HonourSelfCheckoutServer. " +
            $"In CI or production set the environment variable {key.Replace(":", "__")}.";
    }
}
