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

            var added = repo.Add(new Player { Username = "Magictouch", Email = "magic@test.dk", TruckName = "Iron Hammer" });

            Assert.True(added.Id > 0);
            Assert.Equal(countBefore + 1, repo.GetAll().Count());
            Assert.NotNull(repo.GetByUsername("magictouch"));
        }

        [Fact]
        public void EmailExists_IsCaseInsensitive()
        {
            var repo = new PlayersRepository();
            Assert.True(repo.EmailExists("FREDERIK@torquewars.dk"));
            Assert.False(repo.EmailExists("ny@test.dk"));
        }
    }
}
