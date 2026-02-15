using System.Security.Cryptography;
using System.Text;

namespace InfoTrack.Utilities
{
    public static class PasswordHasher
    {
        private const string BcryptPrefix = "bcrypt$";

        public static string HashForStorage(string plainText)
        {
            // Prefix to allow backward-compatible verification/upgrades from legacy SHA256 hex.
            return BcryptPrefix + BCrypt.Net.BCrypt.HashPassword(plainText, workFactor: 12);
        }

        public static bool VerifyAndMaybeUpgrade(string storedHash, string plainText, out string? upgradedHash)
        {
            upgradedHash = null;

            if (string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            if (storedHash.StartsWith(BcryptPrefix))
            {
                var bcryptHash = storedHash.Substring(BcryptPrefix.Length);
                return BCrypt.Net.BCrypt.Verify(plainText, bcryptHash);
            }

            // Legacy format: SHA256 hex lowercase.
            var legacy = Sha256Hex(plainText);
            if (!string.Equals(storedHash, legacy, System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            upgradedHash = HashForStorage(plainText);
            return true;
        }

        private static string Sha256Hex(string input)
        {
            using var sha256Hash = SHA256.Create();
            var bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(input));
            var builder = new StringBuilder(bytes.Length * 2);
            for (var i = 0; i < bytes.Length; i++)
            {
                builder.Append(bytes[i].ToString("x2"));
            }
            return builder.ToString();
        }
    }
}

