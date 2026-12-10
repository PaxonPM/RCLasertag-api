using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public enum SavePlayerResult
    {
        Saved,
        UsernameTaken,
        EmailTaken
    }

    public interface IPlayersRepository
    {
        IEnumerable<Player> GetAll();
        Player? GetById(int id);
        Player? GetByUsername(string username);

        // Tjekker og gemmer i ét trin, så to ikke kan få samme brugernavn eller email
        SavePlayerResult Add(Player player);
        SavePlayerResult Rename(Player player, string newUsername);

        bool SetAvatar(string username, string avatar);
        Player? Update(Player player);
        bool Remove(string username);
        bool RecordMatchResult(int playerId, bool won, int hitsLanded);
    }
}
