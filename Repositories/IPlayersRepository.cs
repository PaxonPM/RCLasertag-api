using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IPlayersRepository
    {
        IEnumerable<Player> GetAll();
        Player? GetByUsername(string username);
        bool UsernameExists(string username);
        bool EmailExists(string email);

        // Hasher passwordet og gemmer spilleren
        Player Add(Player player, string password);

        // True hvis brugernavnet findes og passwordet passer
        bool VerifyPassword(string username, string password);

        // Skifter spillerens profilikon. False hvis spilleren ikke findes.
        bool SetAvatar(string username, string avatar);

        /// <summary>Gemmer ændringer på en eksisterende spiller (matches på Id). Returnerer null hvis den ikke findes.</summary>
        Player? Update(Player player);

        /// <summary>Fjerner spilleren helt (også fra leaderboardet). False hvis spilleren ikke findes.</summary>
        bool Remove(string username);

        /// <summary>Lægger en færdig kamp til spillerens statistik. False hvis spilleren ikke findes.</summary>
        bool RecordMatchResult(string username, bool won, int hitsLanded);
    }
}
