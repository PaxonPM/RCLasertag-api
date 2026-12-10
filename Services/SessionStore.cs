using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RCLasertag_api.Data;
using RCLasertag_api.Models;

namespace RCLasertag_api.Services
{
    // Hvem der er logget ind, og hvor længe
    public class SessionStore
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

        private readonly AppDbContext _db;
        private readonly TimeProvider _time;

        public SessionStore(AppDbContext db, TimeProvider time)
        {
            _db = db;
            _time = time;
        }

        private DateTime Now => _time.GetUtcNow().UtcDateTime;

        public async Task<string> CreateAsync(Player player)
        {
            // Ryd op ved hvert login, så gamle logins ikke hober sig op
            var now = Now;
            await _db.Sessions.Where(s => s.ExpiresAt <= now).ExecuteDeleteAsync();

            var token = Guid.NewGuid().ToString("N");
            _db.Sessions.Add(new Session { TokenHash = Hash(token), PlayerId = player.Id, ExpiresAt = now + Lifetime });
            await _db.SaveChangesAsync();
            return token;
        }

        public async Task<string?> GetUsernameAsync(string token)
        {
            var hash = Hash(token);
            var now = Now;
            return await _db.Sessions
                .Where(s => s.TokenHash == hash && s.ExpiresAt > now)
                .Select(s => s.Player!.Username)
                .FirstOrDefaultAsync();
        }

        public async Task RemoveAsync(string token)
        {
            var hash = Hash(token);
            await _db.Sessions.Where(s => s.TokenHash == hash).ExecuteDeleteAsync();
        }

        public async Task RemoveAllAsync(Player player, string? exceptToken = null)
        {
            var keep = exceptToken == null ? null : Hash(exceptToken);
            await _db.Sessions.Where(s => s.PlayerId == player.Id && s.TokenHash != keep).ExecuteDeleteAsync();
        }

        private static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
