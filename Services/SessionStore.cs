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

        // Når en spiller fjernes, skal alle dens logins ugyldiggøres med det samme -
        // ellers kunne et gammelt token bruges, hvis brugernavnet oprettes igen.
        public void RemoveUser(string username)
        {
            foreach (var (token, name) in _sessions)
            {
                if (name.Equals(username, StringComparison.OrdinalIgnoreCase))
                    _sessions.TryRemove(token, out _);
            }
        }

        // Når en spiller skifter navn, skal dens logins følge med -
        // ellers peger tokenet på det gamle navn, og fx skift af ikon giver 403.
        public void RenameUser(string oldUsername, string newUsername)
        {
            foreach (var (token, username) in _sessions)
            {
                if (username.Equals(oldUsername, StringComparison.OrdinalIgnoreCase))
                    _sessions[token] = newUsername;
            }
        }
    }
}
