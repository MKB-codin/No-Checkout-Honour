namespace HonourSelfCheckoutServer.Configuration
{
    /// <summary>Bound from the "Encryption" configuration section.</summary>
    public sealed class EncryptionOptions
    {
        public const string SectionName = "Encryption";

        /// <summary>
        /// Required. Base64-encoded AES key that decodes to 16, 24 or 32 bytes
        /// (32 bytes = AES-256 is recommended).
        /// </summary>
        public string AesKey { get; set; } = string.Empty;

        public static bool TryDecodeKey(string? value, out byte[] key)
        {
            key = Array.Empty<byte>();
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var buffer = new byte[value.Length];
            if (!Convert.TryFromBase64String(value.Trim(), buffer, out int written))
                return false;

            if (written is not (16 or 24 or 32))
                return false;

            key = buffer[..written];
            return true;
        }
    }
}
