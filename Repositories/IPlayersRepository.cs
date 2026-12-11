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
        Task<List<Player>> GetAllAsync();
        Task<Player?> GetByUsernameAsync(string username);
        Task<SavePlayerResult> AddAsync(Player player);
        Task<SavePlayerResult> RenameAsync(Player player, string newUsername);
        Task UpdateAsync(Player player);
        Task RemoveAsync(Player player);
        // Sætter alles sejre, nederlag og træffere til 0
        Task ResetStatsAsync();
    }
}
