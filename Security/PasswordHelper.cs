using Microsoft.AspNetCore.Identity;

namespace RCLasertag_api.Security
{
    public static class PasswordHelper
    {
        private static readonly PasswordHasher<object> Hasher = new();
        private static readonly object User = new();

        public static string Hash(string password) => Hasher.HashPassword(User, password);

        public static bool Verify(string hash, string password)
        {
            if (string.IsNullOrEmpty(hash)) return false;
            return Hasher.VerifyHashedPassword(User, hash, password) != PasswordVerificationResult.Failed;
        }
    }
}
