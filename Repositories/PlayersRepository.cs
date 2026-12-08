using RCLasertag_api.Models;
using RCLasertag_api.Security;

namespace RCLasertag_api.Repositories
{
    // Mock data i hukommelsen. Nye spillere forsvinder når API'en genstartes.
    // Skift til en database-implementering af IPlayersRepository senere.
    public class PlayersRepository : IPlayersRepository
    {
        private readonly List<Player> _players =
        [
            Seed(1,  "RubberDuck",  "Inferno X",   142, 18, 3891),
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

        // Alle mock-spillere har passwordet "torque123".
        // Hashen beregnes én gang (det er bevidst langsomt at hashe) og deles af alle seeds.
        public const string SeedPassword = "torque123";
        private static readonly Lazy<string> SeedPasswordHash = new(() => PasswordHelper.Hash(SeedPassword));

        private static Player Seed(int id, string username, string truck, int wins, int losses, int hits) => new()
        {
            Id = id,
            Username = username,
            Email = $"{username.ToLower()}@torquewars.dk",
            PasswordHash = SeedPasswordHash.Value,
            TruckName = truck,
            CreatedAt = new DateTime(2026, 9, 1).AddDays(id * 5),
            Wins = wins,
            Losses = losses,
            HitsLanded = hits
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

        public Player Add(Player player)
        {
            lock (_lock)
            {
                player.Id = _players.Count == 0 ? 1 : _players.Max(p => p.Id) + 1;
                player.CreatedAt = DateTime.Now;
                _players.Add(player);
                return player;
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
    }
}
