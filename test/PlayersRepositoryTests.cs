using RCLasertag_api.Models;
using RCLasertag_api.Repositories;

namespace test
{
    public class PlayersRepositoryTests
    {
        [Fact]
        public void GetByUsername_IsCaseInsensitive()
        {
            var repo = new PlayersRepository();
            Assert.NotNull(repo.GetByUsername("FREDERIK"));
        }

        [Fact]
        public void GetByUsername_Unknown_ReturnsNull()
        {
            var repo = new PlayersRepository();
            Assert.Null(repo.GetByUsername("findesikke"));
        }

        [Fact]
        public void Add_AssignsIdAndCanBeFound()
        {
            var repo = new PlayersRepository();
            var countBefore = repo.GetAll().Count();

            var added = repo.Add(new Player { Username = "Magictouch", Email = "magic@test.dk", TruckName = "Iron Hammer" }, "hemmelig1");

            Assert.True(added.Id > 0);
            Assert.Equal(countBefore + 1, repo.GetAll().Count());
            Assert.NotNull(repo.GetByUsername("magictouch"));
        }

        [Fact]
        public void Seed_HasExactlyOneAdmin_RubberDuck()
        {
            var repo = new PlayersRepository();
            var admin = Assert.Single(repo.GetAll(), p => p.IsAdmin);
            Assert.Equal("RubberDuck", admin.Username);
        }

        [Fact]
        public void Remove_ExistingPlayer_RemovesItAndReturnsTrue()
        {
            var repo = new PlayersRepository();
            var countBefore = repo.GetAll().Count();

            Assert.True(repo.Remove("FREDERIK"));

            Assert.Null(repo.GetByUsername("frederik"));
            Assert.Equal(countBefore - 1, repo.GetAll().Count());
        }

        [Fact]
        public void Remove_UnknownPlayer_ReturnsFalseAndRemovesNothing()
        {
            var repo = new PlayersRepository();
            var countBefore = repo.GetAll().Count();

            Assert.False(repo.Remove("findesikke"));
            Assert.Equal(countBefore, repo.GetAll().Count());
        }

        [Fact]
        public void Remove_RemovedPlayerCanNoLongerPassVerifyPassword()
        {
            var repo = new PlayersRepository();
            repo.Remove("frederik");

            Assert.False(repo.VerifyPassword("frederik", PlayersRepository.SeedPassword));
        }

        [Fact]
        public void EmailExists_IsCaseInsensitive()
        {
            var repo = new PlayersRepository();
            Assert.True(repo.EmailExists("FREDERIK@torquewars.dk"));
            Assert.False(repo.EmailExists("ny@test.dk"));
        }

        [Fact]
        public void Update_ReplacesPlayer()
        {
            var repo = new PlayersRepository();
            var player = repo.GetByUsername("frederik")!;

            player.Username = "Fred_99";
            var updated = repo.Update(player);

            Assert.NotNull(updated);
            Assert.NotNull(repo.GetByUsername("fred_99"));
            Assert.Null(repo.GetByUsername("frederik"));
        }

        [Fact]
        public void Update_Unknown_ReturnsNull()
        {
            var repo = new PlayersRepository();
            Assert.Null(repo.Update(new Player { Id = 999, Username = "ghost" }));
        }

        [Fact]
        public void VerifyPassword_Correct_ReturnsTrue()
        {
            var repo = new PlayersRepository();
            Assert.True(repo.VerifyPassword("frederik", PlayersRepository.SeedPassword));
        }

        [Fact]
        public void VerifyPassword_Wrong_ReturnsFalse()
        {
            var repo = new PlayersRepository();
            Assert.False(repo.VerifyPassword("frederik", "forkert"));
        }

        [Fact]
        public void VerifyPassword_UnknownUser_ReturnsFalse()
        {
            var repo = new PlayersRepository();
            Assert.False(repo.VerifyPassword("findesikke", PlayersRepository.SeedPassword));
        }

        [Fact]
        public void VerifyPassword_UsernameIsCaseInsensitive()
        {
            var repo = new PlayersRepository();
            Assert.True(repo.VerifyPassword("FREDERIK", PlayersRepository.SeedPassword));
        }

        [Fact]
        public void VerifyPassword_IsCaseSensitive()
        {
            var repo = new PlayersRepository();
            Assert.False(repo.VerifyPassword("frederik", PlayersRepository.SeedPassword.ToUpper()));
        }

        [Fact]
        public void VerifyPassword_NewPlayer_UsesOwnPassword()
        {
            var repo = new PlayersRepository();
            repo.Add(new Player { Username = "Magictouch", Email = "magic@test.dk", TruckName = "Iron Hammer" }, "hemmelig1");

            Assert.True(repo.VerifyPassword("Magictouch", "hemmelig1"));
            Assert.False(repo.VerifyPassword("Magictouch", PlayersRepository.SeedPassword));
        }

        [Fact]
        public void SeedPlayers_AllHaveAValidAvatar()
        {
            var repo = new PlayersRepository();
            Assert.All(repo.GetAll(), player => Assert.Contains(player.Avatar, Player.AvailableAvatars));
        }

        [Fact]
        public void SetAvatar_ExistingPlayer_UpdatesAvatar()
        {
            var repo = new PlayersRepository();

            Assert.True(repo.SetAvatar("FREDERIK", "cactus"));
            Assert.Equal("cactus", repo.GetByUsername("frederik")!.Avatar);
        }

        [Fact]
        public void SetAvatar_UnknownPlayer_ReturnsFalse()
        {
            var repo = new PlayersRepository();
            Assert.False(repo.SetAvatar("findesikke", "cactus"));
        }
    }
}
