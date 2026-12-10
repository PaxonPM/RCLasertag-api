using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public interface IMatchesRepository
    {
        Task<Match?> GetByIdAsync(int id);
        Task<Match?> GetActiveAsync();
        Task AddAsync(Match match);
        Task<Match?> UpdateActiveAsync(Action<Match> change);
    }
}
