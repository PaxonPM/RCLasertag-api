using Microsoft.AspNetCore.Identity;

namespace RCLasertag_api.Security
{
    // Hashing af passwords med ASP.NET Core's indbyggede PasswordHasher
    // (PBKDF2 med tilfældigt salt - saltet ligger inde i selve hash-strengen).
    public static class PasswordHelper
    {
        private static readonly PasswordHasher<object> Hasher = new();
        private static readonly object User = new(); // PasswordHasher bruger ikke brugerobjektet

        public static string Hash(string password) => Hasher.HashPassword(User, password);

        public static bool Verify(string hash, string password)
        {
            if (string.IsNullOrEmpty(hash)) return false;
            return Hasher.VerifyHashedPassword(User, hash, password) != PasswordVerificationResult.Failed;
        }
    }
}
