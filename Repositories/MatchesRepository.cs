using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    // Mock-data i hukommelsen, ligesom PlayersRepository.
    // Kampe forsvinder når API'en genstartes.
    public class MatchesRepository : IMatchesRepository
    {
        private readonly List<Match> _matches = [];
        private readonly object _lock = new();
        private int _nextId = 1;

        public Match? GetById(int id)
        {
            lock (_lock) return _matches.FirstOrDefault(m => m.Id == id);
        }

        public Match? GetActive()
        {
            lock (_lock) return FindActive();
        }

        public Match Add(Match match)
        {
            lock (_lock)
            {
                // Der står kun to biler i arenaen, så der kan kun være én aktiv kamp.
                foreach (var old in _matches.Where(m => m.IsActive))
                    old.Status = MatchStatus.Cancelled;

                match.Id = _nextId++;
                match.CreatedAt = DateTime.UtcNow;
                _matches.Add(match);
                return match;
            }
        }

        public Match? UpdateActive(Func<Match, bool> change, out bool changed)
        {
            lock (_lock)
            {
                var match = FindActive();
                changed = match != null && change(match);
                return match;
            }
        }

        public void RenamePlayer(string oldUsername, string newUsername)
        {
            lock (_lock)
            {
                foreach (var match in _matches)
                {
                    if (match.Player1Username.Equals(oldUsername, StringComparison.OrdinalIgnoreCase))
                        match.Player1Username = newUsername;
                    if (match.Player2Username.Equals(oldUsername, StringComparison.OrdinalIgnoreCase))
                        match.Player2Username = newUsername;
                }
            }
        }

        private Match? FindActive() =>
            _matches.Where(m => m.IsActive).OrderByDescending(m => m.Id).FirstOrDefault();
    }
}
