namespace RCLasertag_api.Models
{
    public class Player
    {
        public static readonly string[] AvailableTrucks =
        [
            "Inferno X", "Dust Devil", "Iron Hammer", "Sand Viper"
        ];

        public static readonly string[] AvailableAvatars =
        [
            "flame", "bolt", "skull", "crown", "wrench", "target", "tire", "cactus"
        ];

        // giver konflikt med frontendens sider
        public static readonly string[] ReservedUsernames =
        [
            "register", "login", "leaderboard", "about", "home", "index", "api", "match"
        ];

        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";

        public string PasswordHash { get; set; } = "";
        public string TruckName { get; set; } = "";
        public string Avatar { get; set; } = AvailableAvatars[0];

        // Administratorer kan fjerne andre brugere. Sættes aldrig ud fra klientens input.
        public bool IsAdmin { get; set; }

        public DateTime CreatedAt { get; set; }

        public int Wins { get; set; }
        public int Losses { get; set; }
        public int HitsLanded { get; set; }

        public int MatchesPlayed => Wins + Losses;
        public double WinRate => MatchesPlayed == 0 ? 0 : (double)Wins / MatchesPlayed * 100;

        // midlertidig pointformel
        public int Score => Wins * 100 + HitsLanded * 2;

        public void RecordMatch(bool won, int hitsLanded)
        {
            if (won) Wins++;
            else Losses++;
            HitsLanded += hitsLanded;
        }
    }
}
