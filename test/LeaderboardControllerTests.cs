using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace test
{
    public class LeaderboardControllerTests
    {
        private readonly PlayersRepository _repo = new();

        private IEnumerable<PlayerProfileDto> GetLeaderboard()
        {
            var result = new LeaderboardController(_repo).GetLeaderboard();
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(200, ok.StatusCode);
            return Assert.IsAssignableFrom<IEnumerable<PlayerProfileDto>>(ok.Value);
        }

        [Fact]
        public void GetLeaderboard_ReturnsOk()
        {
            Assert.NotEmpty(GetLeaderboard());
        }

        [Fact]
        public void GetLeaderboard_IsSortedByWinsDescending()
        {
            _repo.Add(new Player { Username = "challenger", Wins = 135 }, "hemmelig1");

            var players = GetLeaderboard().ToArray();

            Assert.Equal("RubberDuck", players[0].Username);
            Assert.Equal(142, players[0].Wins);
            Assert.Equal("challenger", players[1].Username);
            Assert.Equal(players.Select(p => p.Wins).OrderByDescending(wins => wins), players.Select(p => p.Wins));
        }

        [Fact]
        public void GetLeaderboard_SameWins_FewestLossesFirst()
        {
            _repo.Add(new Player { Username = "challenger", Wins = 142, Losses = 17 }, "hemmelig1");

            Assert.Equal(new[] { "challenger", "RubberDuck" }, GetLeaderboard().Take(2).Select(p => p.Username));
        }

        [Fact]
        public void GetLeaderboard_IncludesWinsAndLosses()
        {
            var player = Assert.Single(GetLeaderboard(), p => p.Username == "RubberDuck");

            Assert.Equal(142, player.Wins);
            Assert.Equal(18, player.Losses);
        }

        [Fact]
        public void GetLeaderboard_IncludesNewlyRegisteredPlayer()
        {
            var registration = new PlayersController(_repo, new MatchesRepository(), new SessionStore(TimeProvider.System)).Register(new RegisterPlayerDto
            {
                Username = "newpilot",
                Email = "newpilot@example.com",
                TruckName = "Inferno X",
                Password = "hemmelig1"
            });
            Assert.IsType<CreatedAtActionResult>(registration.Result);

            var player = Assert.Single(GetLeaderboard(), p => p.Username == "newpilot");

            Assert.Equal(0, player.Wins);
            Assert.Equal(0, player.Losses);
        }
    }
}
