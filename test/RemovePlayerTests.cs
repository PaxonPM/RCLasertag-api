using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace test
{
    // US25: som administrator kan jeg fjerne en bruger, så leaderboardet er fri for falske profiler
    public class RemovePlayerTests
    {
        // RubberDuck er administrator i mock-dataen
        private const string Admin = "RubberDuck";

        private readonly PlayersRepository _repo = new();
        private readonly SessionStore _sessions = new(TimeProvider.System);
        private readonly PlayersController _controller;

        public RemovePlayerTests()
        {
            _controller = new PlayersController(_repo, new MatchesRepository(), _sessions);
        }

        [Fact]
        public void Remove_AsAdmin_ReturnsNoContentAndPlayerIsGone()
        {
            var result = _controller.LoggedInAs(Admin).Remove("frederik");

            Assert.IsType<NoContentResult>(result);
            Assert.Null(_repo.GetByUsername("frederik"));
        }

        [Fact]
        public void Remove_UsernameInOtherCase_RemovesPlayer()
        {
            var result = _controller.LoggedInAs(Admin).Remove("FREDERIK");

            Assert.IsType<NoContentResult>(result);
            Assert.Null(_repo.GetByUsername("frederik"));
        }

        [Fact]
        public void Remove_OnlyRemovesThatPlayer()
        {
            var countBefore = _repo.GetAll().Count();

            _controller.LoggedInAs(Admin).Remove("frederik");

            Assert.Equal(countBefore - 1, _repo.GetAll().Count());
            Assert.NotNull(_repo.GetByUsername("dustqueen"));
        }

        // Acceptkriterie: brugeren kan ikke længere ses på leaderboardet
        [Fact]
        public void Remove_PlayerDisappearsFromLeaderboard()
        {
            _controller.LoggedInAs(Admin).Remove("frederik");

            var result = new LeaderboardController(_repo).GetLeaderboard();
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var players = Assert.IsAssignableFrom<IEnumerable<PlayerProfileDto>>(ok.Value);
            Assert.DoesNotContain(players, p => p.Username == "frederik");
        }

        // Acceptkriterie: brugeren kan ikke længere logge ind
        [Fact]
        public void Remove_PlayerCanNoLongerLogIn()
        {
            _controller.LoggedInAs(Admin).Remove("frederik");

            var login = new AuthController(_repo, _sessions)
                .Login(new LoginDto { Username = "frederik", Password = PlayersRepository.SeedPassword });

            Assert.IsType<UnauthorizedObjectResult>(login.Result);
        }

        [Fact]
        public void Remove_InvalidatesTheRemovedPlayersExistingLogins()
        {
            var removedToken = _sessions.Create("frederik");
            var otherToken = _sessions.Create("dustqueen");

            _controller.LoggedInAs(Admin).Remove("frederik");

            Assert.Null(_sessions.GetUsername(removedToken));
            Assert.Equal("dustqueen", _sessions.GetUsername(otherToken));
        }

        [Fact]
        public void Remove_AsRegularPlayer_ReturnsForbiddenAndRemovesNothing()
        {
            var result = _controller.LoggedInAs("frederik").Remove("dustqueen");

            var forbidden = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, forbidden.StatusCode);
            Assert.NotNull(_repo.GetByUsername("dustqueen"));
        }

        [Fact]
        public void Remove_UnknownPlayerAsRegularPlayer_ReturnsForbidden_NotNotFound()
        {
            // Almindelige spillere må ikke kunne bruge endpointet til at finde ud af hvem der findes
            var result = _controller.LoggedInAs("frederik").Remove("findesikke");

            var forbidden = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, forbidden.StatusCode);
        }

        [Fact]
        public void Remove_UnknownPlayerAsAdmin_ReturnsNotFound()
        {
            var result = _controller.LoggedInAs(Admin).Remove("findesikke");

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public void Remove_Administrator_ReturnsBadRequestAndKeepsThem()
        {
            // Gælder også når administratoren prøver at fjerne sig selv
            var result = _controller.LoggedInAs(Admin).Remove(Admin);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(_repo.GetByUsername(Admin));
        }

        [Fact]
        public void Register_NewPlayer_IsNeverAdmin()
        {
            _controller.Register(new RegisterPlayerDto
            {
                Username = "Magictouch",
                Email = "magic@test.dk",
                Password = "hemmelig1",
                TruckName = "Iron Hammer"
            });

            Assert.False(_repo.GetByUsername("Magictouch")!.IsAdmin);
        }
    }
}