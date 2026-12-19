namespace HonourSelfCheckoutServer.Configuration
{
    /// <summary>Bound from the "Stripe" configuration section.</summary>
    public sealed class StripeOptions
    {
        public const string SectionName = "Stripe";

        /// <summary>Required. Stripe secret (sk_...) or restricted (rk_...) key.</summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>Optional. Publishable key (pk_...); not used by the server itself.</summary>
        public string PublishableKey { get; set; } = string.Empty;
    }
}
