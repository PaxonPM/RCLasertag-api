using RCLasertag_api.MockData;
using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    // TODO: database i stedet for mock data
    public class PlayersRepository : IPlayersRepository
    {
        private readonly List<Player> _players = MockPlayers.Create();
        private readonly object _lock = new();
        private int _nextId; // et id genbruges aldrig, heller ikke når en spiller slettes

        public PlayersRepository()
        {
            _nextId = _players.Max(p => p.Id) + 1;
        }

        public IEnumerable<Player> GetAll()
        {
            lock (_lock) return _players.ToList();
        }

        public Player? GetById(int id)
        {
            lock (_lock) return _players.FirstOrDefault(p => p.Id == id);
        }

        public Player? GetByUsername(string username)
        {
            lock (_lock) return FindByUsername(username);
        }

        public SavePlayerResult Add(Player player)
        {
            lock (_lock)
            {
                if (FindByUsername(player.Username) != null) return SavePlayerResult.UsernameTaken;
                if (_players.Any(p => p.Email.Equals(player.Email, StringComparison.OrdinalIgnoreCase)))
                    return SavePlayerResult.EmailTaken;

                player.Id = _nextId++;
                player.CreatedAt = DateTime.UtcNow;
                _players.Add(player);
                return SavePlayerResult.Saved;
            }
        }

        public SavePlayerResult Rename(Player player, string newUsername)
        {
            lock (_lock)
            {
                // man må gerne skifte store/små bogstaver i sit eget navn
                var existing = FindByUsername(newUsername);
                if (existing != null && existing.Id != player.Id) return SavePlayerResult.UsernameTaken;

                player.Username = newUsername;
                return SavePlayerResult.Saved;
            }
        }

        public bool SetAvatar(string username, string avatar)
        {
            lock (_lock)
            {
                var player = FindByUsername(username);
                if (player == null) return false;

                player.Avatar = avatar;
                return true;
            }
        }

        public bool Remove(string username)
        {
            lock (_lock)
                return _players.RemoveAll(p =>
                    p.Username.Equals(username, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        public bool RecordMatchResult(int playerId, bool won, int hitsLanded)
        {
            lock (_lock)
            {
                var player = _players.FirstOrDefault(p => p.Id == playerId);
                if (player == null) return false;

                if (won) player.Wins++;
                else player.Losses++;
                player.HitsLanded += Math.Max(0, hitsLanded);
                return true;
            }
        }

        public Player? Update(Player player)
        {
            lock (_lock)
            {
                var index = _players.FindIndex(p => p.Id == player.Id);
                if (index == -1) return null;

                _players[index] = player;
                return player;
            }
        }

        // Skal kaldes med _lock holdt
        private Player? FindByUsername(string username) =>
            _players.FirstOrDefault(p => p.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
    }
}
