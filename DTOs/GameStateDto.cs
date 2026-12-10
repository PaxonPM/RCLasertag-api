namespace RCLasertag_api.DTOs
{
    // samme felter som GameState i hp_game.py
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
