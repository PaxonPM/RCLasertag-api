using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IMatchesRepository
    {
        Match? GetById(int id);
        Match? GetActive();
        Match Add(Match match);
        (Match? Match, bool Changed) UpdateActive(Func<Match, bool> change);
    }
}
