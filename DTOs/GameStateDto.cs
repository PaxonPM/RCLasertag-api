namespace RCLasertag_api.DTOs
{
    // Det Pi 1 (værten) sender, hver gang spillets tilstand ændrer sig.
    // Felterne svarer til GameState-snapshot i hp_game.py.
    public class GameStateDto
    {
        public int Round { get; set; }
        public string Phase { get; set; } = "";  // LOBBY / COUNTDOWN / PLAYING / RESULT / REMATCH
        public int Hp1 { get; set; }
        public int Hp2 { get; set; }
        public int? Winner { get; set; }          // 1, 2 eller null
        public int MaxHp { get; set; }
    }
}
