using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IMatchesRepository
    {
        Match? GetById(int id);
        Match? GetActive();
        Match Add(Match match);
        Match? UpdateActive(Func<Match, bool> change, out bool changed);
        void RenamePlayer(string oldUsername, string newUsername);
    }
}
