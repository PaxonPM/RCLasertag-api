using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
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
                // kun én aktiv kamp ad gangen
                foreach (var old in _matches.Where(m => m.IsActive))
                    old.Status = MatchStatus.Cancelled;

                match.Id = _nextId++;
                match.CreatedAt = DateTime.UtcNow;
                _matches.Add(match);
                return match;
            }
        }

        public (Match? Match, bool Changed) UpdateActive(Func<Match, bool> change)
        {
            lock (_lock)
            {
                var match = FindActive();
                return (match, match != null && change(match));
            }
        }

        private Match? FindActive() =>
            _matches.Where(m => m.IsActive).OrderByDescending(m => m.Id).FirstOrDefault();
    }
}
