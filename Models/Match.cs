namespace RCLasertag_api.Models
{
    public enum MatchStatus
    {
        Waiting,    // oprettet, venter på at begge trykker READY på bilerne
        Countdown,  // 3, 2, 1, GO
        Playing,
        Finished,
        Cancelled   // erstattet af en nyere kamp før den blev spillet færdig
    }

    // En kamp mellem to spillere.
    // Player1 = den der inviterede = Pi 1 (venstre side på hjemmesiden)
    // Player2 = den inviterede     = Pi 2 (højre side på hjemmesiden)
    public class Match
    {
        public const int DefaultMaxHp = 10;

        public int Id { get; set; }
        public string Player1Username { get; set; } = "";
        public string Player2Username { get; set; } = "";

        public int MaxHp { get; set; } = DefaultMaxHp;
        public int Player1Hp { get; set; } = DefaultMaxHp;
        public int Player2Hp { get; set; } = DefaultMaxHp;

        public MatchStatus Status { get; set; } = MatchStatus.Waiting;

        // Pi'ens round_id. Sættes når Pi'erne starter nedtællingen,
        // så kampen kun lytter på den runde der hører til den.
        public int? Round { get; set; }

        public int? WinnerSlot { get; set; } // 1 eller 2
        public DateTime CreatedAt { get; set; }
        public DateTime? FinishedAt { get; set; }

        public bool IsActive => Status is not (MatchStatus.Finished or MatchStatus.Cancelled);

        // Hvert skud tager præcis 1 HP (se hp_game.py), så antal træffere
        // er det HP modstanderen har mistet.
        public int Player1Hits => MaxHp - Player2Hp;
        public int Player2Hits => MaxHp - Player1Hp;

        public string? WinnerUsername => WinnerSlot switch
        {
            1 => Player1Username,
            2 => Player2Username,
            _ => null
        };

        /// <summary>
        /// Opdaterer kampen ud fra den tilstand Pi 1 rapporterer.
        /// Returnerer false hvis rapporten ikke hører til denne kamp.
        /// </summary>
        public bool ApplyGameState(int round, string phase, int hp1, int hp2, int? winner, int maxHp)
        {
            if (!IsActive) return false;

            phase = phase.ToUpperInvariant();

            if (Round == null)
            {
                // Kampen kobles først på en runde, når nedtællingen starter.
                // Så overtager den ikke en runde der allerede var i gang, da kampen blev oprettet.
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
                    break;
            }

            return true;
        }
    }
}
