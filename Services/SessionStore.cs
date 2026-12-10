using System.Collections.Concurrent;

namespace RCLasertag_api.Services
{
    // token -> hvem der er logget ind, og hvor længe
    public class SessionStore
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

        private record Session(string Username, DateTimeOffset ExpiresAt);

        private readonly ConcurrentDictionary<string, Session> _sessions = new();
        private readonly TimeProvider _time;

        public SessionStore(TimeProvider time)
        {
            _time = time;
        }

        public string Create(string username)
        {
            RemoveExpired();

            var token = Guid.NewGuid().ToString("N");
            _sessions[token] = new Session(username, _time.GetUtcNow() + Lifetime);
            return token;
        }

        public string? GetUsername(string token) =>
            _sessions.TryGetValue(token, out var session) && !IsExpired(session) ? session.Username : null;

        public void Remove(string token) => _sessions.TryRemove(token, out _);

        // Når en spiller fjernes, skal alle dens logins ugyldiggøres med det samme -
        // ellers kunne et gammelt token bruges, hvis brugernavnet oprettes igen.
        public void RemoveUser(string username, string? exceptToken = null)
        {
            foreach (var (token, session) in _sessions)
            {
                if (token != exceptToken && session.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
                    _sessions.TryRemove(token, out _);
            }
        }

        public void RenameUser(string oldUsername, string newUsername)
        {
            foreach (var (token, session) in _sessions)
            {
                if (session.Username.Equals(oldUsername, StringComparison.OrdinalIgnoreCase))
                    _sessions[token] = session with { Username = newUsername };
            }
        }

        private bool IsExpired(Session session) => session.ExpiresAt <= _time.GetUtcNow();

        // Kaldes ved hvert login, så gamle logins ikke hober sig op
        private void RemoveExpired()
        {
            foreach (var (token, session) in _sessions)
            {
                if (IsExpired(session))
                    _sessions.TryRemove(token, out _);
            }
        }
    }
}
