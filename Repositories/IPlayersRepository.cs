using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IPlayersRepository
    {
        IEnumerable<Player> GetAll();
        Player? GetByUsername(string username);
        bool UsernameExists(string username);
        bool EmailExists(string email);
        Player Add(Player player, string password);
        bool VerifyPassword(string username, string password);
        bool SetAvatar(string username, string avatar);
        Player? Update(Player player);
        bool Remove(string username);
        bool RecordMatchResult(string username, bool won, int hitsLanded);
    }
}
