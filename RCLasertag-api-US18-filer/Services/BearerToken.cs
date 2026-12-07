namespace RCLasertag_api.Services
{
    // Læser tokenet ud af en "Authorization: Bearer <token>"-header.
    // Bruges af alle endpoints der kræver at spilleren er logget ind.
    public static class BearerToken
    {
        private const string Prefix = "Bearer ";

        // Null hvis headeren mangler eller ikke er på formen "Bearer <token>"
        public static string? Parse(string? authorization)
        {
            if (authorization == null || !authorization.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                return null;

            var token = authorization[Prefix.Length..].Trim();
            return token.Length == 0 ? null : token;
        }
    }
}
