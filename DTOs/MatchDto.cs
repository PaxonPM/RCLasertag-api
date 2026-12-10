using RCLasertag_api.Models;

namespace RCLasertag_api.DTOs
{
    public class MatchDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = "";
        public int MaxHp { get; set; }
        public MatchPlayerDto Player1 { get; set; } = new(); // inviterede, venstre, Pi 1
        public MatchPlayerDto Player2 { get; set; } = new(); // inviteret, højre, Pi 2
        public string? Winner { get; set; }
        public DateTime CreatedAt { get; set; }

        // En spiller er null, hvis den er slettet efter kampen
        public static MatchDto FromMatch(Match m, Player? player1, Player? player2)
        {
            var dto = new MatchDto
            {
                Id = m.Id,
                Status = m.Status.ToString(),
                MaxHp = m.MaxHp,
                Player1 = MatchPlayerDto.FromPlayer(player1, m.Player1Hp),
                Player2 = MatchPlayerDto.FromPlayer(player2, m.Player2Hp),
                CreatedAt = m.CreatedAt
            };
            dto.Winner = m.WinnerSlot switch
            {
                1 => dto.Player1.Username,
                2 => dto.Player2.Username,
                _ => null
            };
            return dto;
        }
    }

    public class MatchPlayerDto
    {
        public string Username { get; set; } = "";
        public string TruckName { get; set; } = "";
        public int Hp { get; set; }

        public static MatchPlayerDto FromPlayer(Player? player, int hp) => new()
        {
            Username = player?.Username ?? "Slettet spiller",
            TruckName = player?.TruckName ?? "",
            Hp = hp
        };
    }
}
