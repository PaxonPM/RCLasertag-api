using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IPlayersRepository
    {
        IEnumerable<Player> GetAll();
        Player? GetByUsername(string username);
        bool UsernameExists(string username);
        bool EmailExists(string email);
        Player Add(Player player);

        /// <summary>Gemmer ændringer på en eksisterende spiller (matches på Id). Returnerer null hvis den ikke findes.</summary>
        Player? Update(Player player);
    }
}
