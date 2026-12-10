using RCLasertag_api.Data;
using RCLasertag_api.Models;
using RCLasertag_api.Security;

namespace RCLasertag_api.MockData
{
    // Testspillere til udvikling. Alle har samme password, så de må ikke bruges i produktion.
    public static class MockPlayers
    {
        public const string Password = "torque123";

        private static readonly string PasswordHash = PasswordHelper.Hash(Password);

        public static void AddIfEmpty(AppDbContext db)
        {
            if (db.Players.Any()) return;

            db.Players.AddRange(Create());
            db.SaveChanges();
        }

        private static List<Player> Create() =>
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

        private static Player Seed(int number, string username, string truck, int wins, int losses, int hits, bool isAdmin = false) => new()
        {
            Username = username,
            Email = $"{username.ToLower()}@torquewars.dk",
            PasswordHash = PasswordHash,
            TruckName = truck,
            Avatar = Player.AvailableAvatars[number % Player.AvailableAvatars.Length],
            CreatedAt = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(number * 5),
            Wins = wins,
            Losses = losses,
            HitsLanded = hits,
            IsAdmin = isAdmin
        };
    }
}
