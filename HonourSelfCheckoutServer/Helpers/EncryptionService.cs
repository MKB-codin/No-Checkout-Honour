using System.Security.Cryptography;
using System.Text;
using HonourSelfCheckoutServer.Configuration;
using Microsoft.Extensions.Options;

namespace HonourSelfCheckoutServer.Helpers
{
    public interface IEncryptionService
    {
        string Encrypt(string plainText);
        string Decrypt(string encryptedText);
    }

    /// <summary>
    /// AES-CBC encryption with a random IV per value; the IV is stored as the first
    /// 16 bytes of the Base64 output. The key comes from Encryption:AesKey.
    /// </summary>
    public sealed class AesEncryptionService : IEncryptionService
    {
        private readonly byte[] _key;

        public AesEncryptionService(IOptions<EncryptionOptions> options)
        {
            if (!EncryptionOptions.TryDecodeKey(options.Value.AesKey, out _key))
                throw new InvalidOperationException(
                    "Encryption:AesKey is missing or invalid. See the Configuration section of README.md.");
        }

        public string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText))
                return plainText;

            using Aes aes = Aes.Create();
            aes.Key = _key;
            aes.GenerateIV();

            using var memoryStream = new MemoryStream();
            memoryStream.Write(aes.IV, 0, aes.IV.Length);
            using (var cryptoStream = new CryptoStream(memoryStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
            {
                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                cryptoStream.Write(plainBytes, 0, plainBytes.Length);
                cryptoStream.FlushFinalBlock();
            }
            return Convert.ToBase64String(memoryStream.ToArray());
        }

        public string Decrypt(string encryptedText)
        {
            if (string.IsNullOrEmpty(encryptedText))
                return encryptedText;

            byte[] encryptedBytes = Convert.FromBase64String(encryptedText);
            using Aes aes = Aes.Create();
            aes.Key = _key;

            using var memoryStream = new MemoryStream(encryptedBytes);
            byte[] iv = new byte[aes.BlockSize / 8];
            memoryStream.ReadExactly(iv);
            aes.IV = iv;

            using var cryptoStream = new CryptoStream(memoryStream, aes.CreateDecryptor(), CryptoStreamMode.Read);
            using var reader = new StreamReader(cryptoStream);
            return reader.ReadToEnd();
        }
    }
}
