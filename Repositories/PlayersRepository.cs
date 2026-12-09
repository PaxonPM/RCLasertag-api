using Microsoft.AspNetCore.Identity;
using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    // Mock data i hukommelsen. Nye spillere forsvinder når API'en genstartes.
    // Skift til en database-implementering af IPlayersRepository senere.
    public class PlayersRepository : IPlayersRepository
    {
        // Alle seed-spillere kan logge ind med dette password
        public const string SeedPassword = "torque123";

        private static readonly PasswordHasher<Player> Hasher = new();

        // Hashing er bevidst langsomt, så seed-hashet beregnes kun én gang
        private static readonly string SeedPasswordHash = Hasher.HashPassword(new Player(), SeedPassword);

        private readonly List<Player> _players =
        [
                       // RubberDuck er administrator i mock-dataen
            Seed(1,  "RubberDuck",  "Inferno X",   142, 18, 3891, isAdmin: true),
            Seed(2,  "TorqueMaster","Iron Hammer", 126, 22, 3407),
            Seed(3,  "NitroPanda",  "Sand Viper",  118, 27, 3204),
            Seed(4,  "SteelHawk",   "Iron Hammer", 110, 30, 2997),
            Seed(5,  "RampageRex",  "Dust Devil",  107, 34, 2941),
            Seed(6,  "GravelGhost", "Sand Viper",  101, 36, 2763),
            Seed(7,  "BoltDriver",  "Inferno X",    98, 40, 2701),
            Seed(8,  "DustViper",   "Dust Devil",   96, 42, 2655),
            Seed(9,  "MaxTraction", "Iron Hammer",  93, 45, 2612),
            Seed(10, "CanyonFox",   "Sand Viper",   90, 46, 2587),
            Seed(11, "frederik",    "Inferno X",    14,  6,  212),
            Seed(12, "dustqueen",   "Dust Devil",    8,  9,  131)
        ];

        private static Player Seed(int id, string username, string truck, int wins, int losses, int hits, bool isAdmin = false) => new()
        {
            Id = id,
            Username = username,
            Email = $"{username.ToLower()}@torquewars.dk",
            PasswordHash = SeedPasswordHash,
            TruckName = truck,
            Avatar = Player.AvailableAvatars[id % Player.AvailableAvatars.Length],
            CreatedAt = new DateTime(2026, 9, 1).AddDays(id * 5),
            Wins = wins,
            Losses = losses,
            HitsLanded = hits,
            IsAdmin = isAdmin
        };
    };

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
