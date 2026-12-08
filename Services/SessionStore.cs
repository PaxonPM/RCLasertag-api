using System.Collections.Concurrent;

namespace RCLasertag_api.Services
{
    // Aktive logins i hukommelsen: token -> brugernavn.
    // Forsvinder når API'en genstartes, ligesom spillerne i PlayersRepository.
    public class SessionStore
    {
        private readonly ConcurrentDictionary<string, string> _sessions = new();

        public string Create(string username)
        {
            var token = Guid.NewGuid().ToString("N");
            _sessions[token] = username;
            return token;
        }

        public string? GetUsername(string token) =>
            _sessions.TryGetValue(token, out var username) ? username : null;

        public void Remove(string token) => _sessions.TryRemove(token, out _);
    }
}
