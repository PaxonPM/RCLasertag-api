namespace RCLasertag_api.Services
{
    public static class BearerToken
    {
        private const string Prefix = "Bearer ";

        public static string? Parse(string? authorization)
        {
            if (authorization == null || !authorization.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            var token = authorization[Prefix.Length..].Trim();
            return token.Length == 0 ? null : token;
        }
    }
}