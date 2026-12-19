using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Xunit;
using HonourSelfCheckoutServer.Configuration;
using HonourSelfCheckoutServer.Helpers;

namespace SelfCheckoutServer.Tests
{
    public class HelperTests
    {
        private static AesEncryptionService CreateEncryptionService(string aesKey) =>
            new AesEncryptionService(Options.Create(new EncryptionOptions { AesKey = aesKey }));

        [Fact]
        public void EncryptionHelperTest()
        {
            // Throwaway key: this test only checks the round trip.
            var encryption = CreateEncryptionService(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            string originalTxt = "ThisNeedsToBeEncryted";
            string encryptedTxt = encryption.Encrypt(originalTxt);
            string decryptedTxt = encryption.Decrypt(encryptedTxt);
            Assert.Equal(originalTxt, decryptedTxt);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not base64!")]
        [InlineData("dG9vLXNob3J0")] // decodes to 9 bytes
        public void EncryptionService_RejectsMissingOrInvalidKey(string aesKey)
        {
            Assert.Throws<InvalidOperationException>(() => CreateEncryptionService(aesKey));
        }

        [Fact]
        public void HashHelperTest()
        {
            string originalTxt = "ThisNeedsToBeHashed";
            string expectedHash = "BD3BE566C6CEE1753A4FCE36E26A641FAC41EAE76F1CD36D28E69E2B4ABED3E5";
            string hashedTxt = HashHelper.Hash(originalTxt);
            Assert.Equal(expectedHash, hashedTxt);
        }
    }
}
