using Microsoft.EntityFrameworkCore;
using RCLasertag_api.Data;
using RCLasertag_api.Models;

namespace RCLasertag_api.Repositories
{
    public class PlayersRepository : IPlayersRepository
    {
        private readonly AppDbContext _db;

        public PlayersRepository(AppDbContext db)
        {
            _db = db;
        }

        // Ældste først
        public Task<List<Player>> GetAllAsync() =>
            _db.Players.AsNoTracking().OrderBy(p => p.Id).ToListAsync();

        public Task<Player?> GetByUsernameAsync(string username) =>
            _db.Players.FirstOrDefaultAsync(p => p.Username == username);

        public Task<SavePlayerResult> AddAsync(Player player)
        {
            player.CreatedAt = DateTime.UtcNow;
            _db.Players.Add(player);
            return SaveIfUniqueAsync(player);
        }

        public Task<SavePlayerResult> RenameAsync(Player player, string newUsername)
        {
            player.Username = newUsername;
            return SaveIfUniqueAsync(player);
        }

        public async Task UpdateAsync(Player player)
        {
            _db.Players.Update(player);
            await _db.SaveChangesAsync();
        }

        public async Task RemoveAsync(Player player)
        {
            // Spillerens kampe skal være hentet, før EF kan tømme deres spillerfelt
            await _db.Matches.Where(m => m.Player1Id == player.Id || m.Player2Id == player.Id).LoadAsync();

            _db.Players.Remove(player);
            await _db.SaveChangesAsync(); // databasen sletter selv spillerens logins
        }
        public Task ResetStatsAsync() =>
    _db.Players.ExecuteUpdateAsync(set => set
        .SetProperty(p => p.Wins, 0)
        .SetProperty(p => p.Losses, 0)
        .SetProperty(p => p.HitsLanded, 0));

        private async Task<SavePlayerResult> SaveIfUniqueAsync(Player player)
        {
            var conflict = await FindConflictAsync(player);
            if (conflict != SavePlayerResult.Saved) return conflict;

            try
            {
                await _db.SaveChangesAsync();
                return SavePlayerResult.Saved;
            }
            catch (DbUpdateException)
            {
                // En anden nåede at tage navnet eller emailen efter tjekket. Databasens unikke index afviste os.
                conflict = await FindConflictAsync(player);
                if (conflict == SavePlayerResult.Saved) throw;
                return conflict;
            }
        }

        private async Task<SavePlayerResult> FindConflictAsync(Player player)
        {
            if (await _db.Players.AnyAsync(p => p.Id != player.Id && p.Username == player.Username))
                return SavePlayerResult.UsernameTaken;
            if (await _db.Players.AnyAsync(p => p.Id != player.Id && p.Email == player.Email))
                return SavePlayerResult.EmailTaken;
            return SavePlayerResult.Saved;
        }
    }
}
