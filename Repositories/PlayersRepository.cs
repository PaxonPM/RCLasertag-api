using Microsoft.AspNetCore.Identity;
using RCLasertag_api.MockData;
using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    // TODO: database i stedet for mock data
    public class PlayersRepository : IPlayersRepository
    {
        private static readonly PasswordHasher<Player> Hasher = new();

        private readonly List<Player> _players = MockPlayers.Create();
        private readonly object _lock = new();

        public IEnumerable<Player> GetAll()
        {
            lock (_lock) return _players.ToList();
        }

        public Player? GetByUsername(string username)
        {
            lock (_lock)
                return _players.FirstOrDefault(p =>
                    p.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }

        public bool UsernameExists(string username) => GetByUsername(username) != null;

        public bool EmailExists(string email)
        {
            lock (_lock)
                return _players.Any(p => p.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }

        public Player Add(Player player, string password)
        {
            player.PasswordHash = Hasher.HashPassword(player, password);

            lock (_lock)
            {
                player.Id = _players.Count == 0 ? 1 : _players.Max(p => p.Id) + 1;
                player.CreatedAt = DateTime.Now;
                _players.Add(player);
                return player;
            }
        }

        public bool SetAvatar(string username, string avatar)
        {
            lock (_lock)
            {
                var player = _players.FirstOrDefault(p =>
                    p.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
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

        public bool RecordMatchResult(string username, bool won, int hitsLanded)
        {
            lock (_lock)
            {
                var player = _players.FirstOrDefault(p =>
                    p.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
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

        public bool VerifyPassword(string username, string password)
        {
            var player = GetByUsername(username);
            if (player == null || string.IsNullOrEmpty(player.PasswordHash)) return false;

            var result = Hasher.VerifyHashedPassword(player, player.PasswordHash, password);
            return result != PasswordVerificationResult.Failed;
        }
    }
}
