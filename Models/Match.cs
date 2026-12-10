namespace RCLasertag_api.Models
{
    public enum MatchStatus
    {
        Waiting,    // venter på READY
        Countdown,  // 3, 2, 1, GO
        Playing,
        Finished,
        Cancelled   // overskrevet af en ny kamp
    }

    // Player1 = inviterer = Pi 1 (venstre)
    // Player2 = inviteret = Pi 2 (højre)
    public class Match
    {
        public const int DefaultMaxHp = 10;

        public int Id { get; set; }
        // Tomme, hvis spilleren er slettet efter kampen
        public int? Player1Id { get; set; }
        public Player? Player1 { get; set; }
        public int? Player2Id { get; set; }
        public Player? Player2 { get; set; }

        public int MaxHp { get; set; } = DefaultMaxHp;
        public int Player1Hp { get; set; } = DefaultMaxHp;
        public int Player2Hp { get; set; } = DefaultMaxHp;

        public MatchStatus Status { get; set; } = MatchStatus.Waiting;

        // round_id fra Pi'en
        public int? Round { get; set; }

        public int? WinnerSlot { get; set; } // 1 eller 2
        public DateTime CreatedAt { get; set; }
        public DateTime? FinishedAt { get; set; }

        public bool IsActive => Status is not (MatchStatus.Finished or MatchStatus.Cancelled);

        // 1 skud = 1 HP
        public int Player1Hits => MaxHp - Player2Hp;
        public int Player2Hits => MaxHp - Player1Hp;

        public bool ApplyGameState(int round, string phase, int hp1, int hp2, int? winner, int maxHp)
        {
            if (!IsActive) return false;

            phase = phase.ToUpperInvariant();

            if (Round == null)
            {
                // vent til næste nedtælling
                if (phase != "COUNTDOWN") return false;
                Round = round;
            }
            else if (Round != round)
            {
                return false;
            }

            if (maxHp > 0) MaxHp = maxHp;
            Player1Hp = Math.Clamp(hp1, 0, MaxHp);
            Player2Hp = Math.Clamp(hp2, 0, MaxHp);

            switch (phase)
            {
                case "COUNTDOWN":
                    Status = MatchStatus.Countdown;
                    break;
                case "PLAYING":
                    Status = MatchStatus.Playing;
                    break;
                case "RESULT":
                case "REMATCH":
                    Status = MatchStatus.Finished;
                    WinnerSlot = winner is 1 or 2 ? winner : null;
                    FinishedAt = DateTime.UtcNow;
                    if (WinnerSlot != null)
                    {
                        Player1?.RecordMatch(won: WinnerSlot == 1, Player1Hits);
                        Player2?.RecordMatch(won: WinnerSlot == 2, Player2Hits);
                    }
                    break;
            }

            return true;
        }
    }
}
