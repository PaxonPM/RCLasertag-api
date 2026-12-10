using Microsoft.EntityFrameworkCore;
using RCLasertag_api.Data;
using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public class MatchesRepository : IMatchesRepository
    {
        private readonly AppDbContext _db;

        public MatchesRepository(AppDbContext db)
        {
            _db = db;
        }

        private IQueryable<Match> MatchesWithPlayers => _db.Matches.Include(m => m.Player1).Include(m => m.Player2);

        public Task<Match?> GetByIdAsync(int id) =>
            MatchesWithPlayers.FirstOrDefaultAsync(m => m.Id == id);

        public Task<Match?> GetActiveAsync() =>
            MatchesWithPlayers
                .Where(m => m.Status != MatchStatus.Finished && m.Status != MatchStatus.Cancelled)
                .OrderByDescending(m => m.Id)
                .FirstOrDefaultAsync();

        public async Task AddAsync(Match match)
        {
            // kun én aktiv kamp ad gangen
            await _db.Matches
                .Where(m => m.Status != MatchStatus.Finished && m.Status != MatchStatus.Cancelled)
                .ExecuteUpdateAsync(update => update.SetProperty(m => m.Status, MatchStatus.Cancelled));

            match.CreatedAt = DateTime.UtcNow;
            _db.Matches.Add(match);
            await _db.SaveChangesAsync();
        }

        // Kampen og spillernes statistik gemmes samlet: enten det hele eller intet
        public async Task<Match?> UpdateActiveAsync(Action<Match> change)
        {
            var match = await GetActiveAsync();
            if (match == null) return null;

            change(match);
            try
            {
                await _db.SaveChangesAsync();
                return match;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Et andet kald ændrede kampen imens. Det gælder, og vores ændring kasseres.
                _db.ChangeTracker.Clear();
                return await GetByIdAsync(match.Id);
            }
        }
    }
}
