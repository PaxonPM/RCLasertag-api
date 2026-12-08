using RCLasertag_api.Models;

namespace RCLasertag_api.DTOs
{
    // Det hjemmesiden får, når den henter en kamp
    public class MatchDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = "";
        public int MaxHp { get; set; }
        public MatchPlayerDto Player1 { get; set; } = new(); // inviterede, venstre, Pi 1
        public MatchPlayerDto Player2 { get; set; } = new(); // inviteret, højre, Pi 2
        public string? Winner { get; set; }
        public DateTime CreatedAt { get; set; }

        public static MatchDto FromMatch(Match m, Func<string, string> truckOf) => new()
        {
            Id = m.Id,
            Status = m.Status.ToString(),
            MaxHp = m.MaxHp,
            Player1 = new MatchPlayerDto { Username = m.Player1Username, TruckName = truckOf(m.Player1Username), Hp = m.Player1Hp },
            Player2 = new MatchPlayerDto { Username = m.Player2Username, TruckName = truckOf(m.Player2Username), Hp = m.Player2Hp },
            Winner = m.WinnerUsername,
            CreatedAt = m.CreatedAt
        };
    }

    public class MatchPlayerDto
    {
        public string Username { get; set; } = "";
        public string TruckName { get; set; } = "";
        public int Hp { get; set; }
    }
}
