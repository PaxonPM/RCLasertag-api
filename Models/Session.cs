namespace RCLasertag_api.Models
{
    // Et login. Tokenet gemmes kun som hash, så det ikke kan bruges, hvis nogen læser tabellen.
    public class Session
    {
        public string TokenHash { get; set; } = "";

        public int PlayerId { get; set; }
        public Player? Player { get; set; }

        public DateTime ExpiresAt { get; set; }
    }
}
