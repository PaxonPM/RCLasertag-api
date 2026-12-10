using RCLasertag_api.Models;

namespace RCLasertag_api.DTOs
{
    // ingen email her, profiler er offentlige
    public class PlayerProfileDto
    {
        public string Username { get; set; } = "";
        public string TruckName { get; set; } = "";
        public string Avatar { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int HitsLanded { get; set; }
        public int MatchesPlayed { get; set; }
        public double WinRate { get; set; }
        public int Score { get; set; }

        public static PlayerProfileDto FromPlayer(Player p) => new()
        {
            Username = p.Username,
            TruckName = p.TruckName,
            Avatar = p.Avatar,
            CreatedAt = p.CreatedAt,
            Wins = p.Wins,
            Losses = p.Losses,
            HitsLanded = p.HitsLanded,
            MatchesPlayed = p.MatchesPlayed,
            WinRate = p.WinRate,
            Score = p.Score
        };
    }
}
