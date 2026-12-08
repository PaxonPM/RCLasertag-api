namespace RCLasertag_api.Models
{
    public class Player
    {
        public static readonly string[] AvailableTrucks =
        [
            "Inferno X", "Dust Devil", "Iron Hammer", "Sand Viper"
        ];

        // Brugernavne der ville kollidere med frontendens sider (fx /register)
        public static readonly string[] ReservedUsernames =
        [
            "register", "login", "leaderboard", "about", "home", "index", "api", "match"
        ];

        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";

        // Kun hashen gemmes - aldrig selve passwordet. Sendes aldrig ud via API'en.
        public string PasswordHash { get; set; } = "";
        public string TruckName { get; set; } = "";
        public DateTime CreatedAt { get; set; }

        public int Wins { get; set; }
        public int Losses { get; set; }
        public int HitsLanded { get; set; }

        public int MatchesPlayed => Wins + Losses;
        public double WinRate => MatchesPlayed == 0 ? 0 : (double)Wins / MatchesPlayed * 100;

        // Simpel pointformel til profilen - justér efter hvad gruppen bliver enige om
        public int Score => Wins * 100 + HitsLanded * 2;
    }
}
