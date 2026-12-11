using System.Net;

namespace test
{
    // User stories om ranglisten
    public class LeaderboardStoryTests : ApiTestBase
    {
        [Fact]
        public async Task US29_ResetLeaderboard_AsAdministrator_ZeroesEveryonesPoints()
        {
            var playersBefore = (await Get("/api/leaderboard")).GetArrayLength();
            await LogInAs("RubberDuck");

            var response = await Client.DeleteAsync("/api/leaderboard");

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var leaderboard = (await Get("/api/leaderboard")).EnumerateArray().ToList();
            Assert.Equal(playersBefore, leaderboard.Count); // ingen spillere er fjernet
            Assert.All(leaderboard, p =>
            {
                Assert.Equal(0, p.GetProperty("wins").GetInt32());
                Assert.Equal(0, p.GetProperty("losses").GetInt32());
                Assert.Equal(0, p.GetProperty("score").GetInt32());
            });
        }

        [Fact]
        public async Task US29_ResetLeaderboard_KeepsPlayersAndTheirLogins()
        {
            await LogInAs("RubberDuck");
            await Client.DeleteAsync("/api/leaderboard");

            Assert.Equal(HttpStatusCode.OK, (await Login("frederik")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/api/players/frederik")).StatusCode);
        }

        [Fact]
        public async Task US29_ResetLeaderboard_AsRegularPlayer_IsForbiddenAndChangesNothing()
        {
            await LogInAs("frederik");

            Assert.Equal(HttpStatusCode.Forbidden, (await Client.DeleteAsync("/api/leaderboard")).StatusCode);
            var profile = await Get("/api/players/frederik");
            Assert.Equal(14, profile.GetProperty("wins").GetInt32());
        }

        [Fact]
        public async Task US29_ResetLeaderboard_WithoutLogin_IsRejected()
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client.DeleteAsync("/api/leaderboard")).StatusCode);
            Assert.Equal(14, (await Get("/api/players/frederik")).GetProperty("wins").GetInt32());
        }
    }
}