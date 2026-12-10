using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RCLasertag_api.Models;

namespace RCLasertag_api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Player> Players => Set<Player>();
        public DbSet<Match> Matches => Set<Match>();
        public DbSet<Session> Sessions => Set<Session>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
        {
            configuration.Properties<DateTime>().HaveConversion<UtcConverter>();
        }

        protected override void OnModelCreating(ModelBuilder model)
        {
            // SQL Server skelner som standard ikke mellem store og små bogstaver,
            // så "Frederik" og "frederik" tæller som samme brugernavn
            model.Entity<Player>(player =>
            {
                player.Property(p => p.Username).HasMaxLength(20);
                player.Property(p => p.Email).HasMaxLength(254);
                player.Property(p => p.PasswordHash).HasMaxLength(200);
                player.Property(p => p.TruckName).HasMaxLength(50);
                player.Property(p => p.Avatar).HasMaxLength(20);

                player.HasIndex(p => p.Username).IsUnique();
                player.HasIndex(p => p.Email).IsUnique();
            });

            model.Entity<Match>(match =>
            {
                // Concurrency token: kommer to resultater på samme tid, bliver kun det første gemt
                match.Property(m => m.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();

                // Kampen bevares, når en spiller slettes. Feltet bliver bare tomt.
                match.HasOne(m => m.Player1).WithMany().HasForeignKey(m => m.Player1Id).OnDelete(DeleteBehavior.ClientSetNull);
                match.HasOne(m => m.Player2).WithMany().HasForeignKey(m => m.Player2Id).OnDelete(DeleteBehavior.ClientSetNull);
            });

            model.Entity<Session>(session =>
            {
                session.HasKey(s => s.TokenHash);
                session.Property(s => s.TokenHash).HasMaxLength(64).IsFixedLength().IsUnicode(false);
                session.HasOne(s => s.Player).WithMany().HasForeignKey(s => s.PlayerId).OnDelete(DeleteBehavior.Cascade);
            });
        }

        // Databasen gemmer ikke, at en tid er UTC, så det sættes på igen ved læsning
        private class UtcConverter() : ValueConverter<DateTime, DateTime>(
            time => time,
            time => DateTime.SpecifyKind(time, DateTimeKind.Utc));
    }
}
