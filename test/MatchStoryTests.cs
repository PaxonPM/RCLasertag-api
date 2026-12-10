using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace test
{
    // User stories om kampe. Pi 1 sender de samme kald som ApiReporter i hp_game.py.
    public class MatchStoryTests : ApiTestBase
    {
        private Task<HttpResponseMessage> PostMatch(string inviter, string opponent) =>
            Client.PostAsJsonAsync("/api/matches", new { inviterUsername = inviter, opponentUsername = opponent });

        private async Task<JsonElement> CreateMatch()
        {
            var response = await PostMatch("frederik", "dustqueen");
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return await ReadJson(response);
        }

        private Task<HttpResponseMessage> PiSends(string phase, int hp1, int hp2, int? winner = null) =>
            Client.PostAsJsonAsync("/api/matches/active/state", new { round = 1, phase, hp1, hp2, winner, maxHp = 10 });

        [Fact]
        public async Task US7_CreateMatch_InviterIsPlayer1AndMatchIsActive()
        {
            var match = await CreateMatch();

            Assert.Equal("frederik", match.GetProperty("player1").GetProperty("username").GetString());
            Assert.Equal("dustqueen", match.GetProperty("player2").GetProperty("username").GetString());
            var active = await Get("/api/matches/active");
            Assert.Equal(match.GetProperty("id").GetInt32(), active.GetProperty("id").GetInt32());
        }

        [Fact]
        public async Task US7_CreateMatch_UnknownOpponent_IsRejected()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await PostMatch("frederik", "findesikke")).StatusCode);
        }

        [Fact]
        public async Task US8_US9_Result_SavesWinnerAndStatsOnce()
        {
            var id = (await CreateMatch()).GetProperty("id").GetInt32();
            await PiSends("COUNTDOWN", 10, 10);
            await PiSends("RESULT", 7, 0, winner: 1);
            await PiSends("RESULT", 7, 0, winner: 1); // Pi 1 prøver igen, hvis svaret gik tabt

            var match = await Get($"/api/matches/{id}");
            Assert.Equal("Finished", match.GetProperty("status").GetString());
            Assert.Equal("frederik", match.GetProperty("winner").GetString());

            var winner = await Get("/api/players/frederik"); // havde 14 sejre og 212 træffere
            Assert.Equal(15, winner.GetProperty("wins").GetInt32());
            Assert.Equal(222, winner.GetProperty("hitsLanded").GetInt32());
            var loser = await Get("/api/players/dustqueen"); // havde 9 nederlag og 131 træffere
            Assert.Equal(10, loser.GetProperty("losses").GetInt32());
            Assert.Equal(134, loser.GetProperty("hitsLanded").GetInt32());
        }

        [Fact]
        public async Task US8_Result_IsStillThereAfterRestart()
        {
            var id = (await CreateMatch()).GetProperty("id").GetInt32();
            await PiSends("COUNTDOWN", 10, 10);
            await PiSends("RESULT", 7, 0, winner: 1);

            using var restartedApi = StartApi();
            var client = restartedApi.CreateClient();

            var match = await client.GetFromJsonAsync<JsonElement>($"/api/matches/{id}");
            Assert.Equal("frederik", match.GetProperty("winner").GetString());
            var winner = await client.GetFromJsonAsync<JsonElement>("/api/players/frederik");
            Assert.Equal(15, winner.GetProperty("wins").GetInt32());
        }

        [Fact]
        public async Task US25_RemovedPlayersMatch_IsNotGivenToNewPlayerWithSameName()
        {
            var id = (await CreateMatch()).GetProperty("id").GetInt32();
            await PiSends("COUNTDOWN", 10, 10);

            await LogInAs("RubberDuck");
            await Client.DeleteAsync("/api/players/dustqueen");
            await Client.PostAsJsonAsync("/api/players",
                new { username = "dustqueen", email = "ny@test.dk", password = "hemmelig1", truckName = "Dust Devil" });
            await PiSends("RESULT", 0, 3, winner: 2);

            var newPlayer = await Get("/api/players/dustqueen");
            Assert.Equal(0, newPlayer.GetProperty("matchesPlayed").GetInt32());
            var match = await Get($"/api/matches/{id}");
            Assert.Equal("Slettet spiller", match.GetProperty("player2").GetProperty("username").GetString());
            Assert.Equal("Slettet spiller", match.GetProperty("winner").GetString());
        }

        [Fact]
        public async Task US10_Match_StartsWithCountdownWhenPlayersAreReady()
        {
            var match = await CreateMatch();
            Assert.Equal("Waiting", match.GetProperty("status").GetString());

            var afterReady = await ReadJson(await PiSends("COUNTDOWN", 10, 10));

            Assert.Equal("Countdown", afterReady.GetProperty("status").GetString());
        }

        [Fact]
        public async Task US11_Hit_LowersHp()
        {
            await CreateMatch();
            await PiSends("COUNTDOWN", 10, 10);

            var match = await ReadJson(await PiSends("PLAYING", 7, 10));

            Assert.Equal("Playing", match.GetProperty("status").GetString());
            Assert.Equal(7, match.GetProperty("player1").GetProperty("hp").GetInt32());
            Assert.Equal(10, match.GetProperty("player2").GetProperty("hp").GetInt32());
        }
    }
}
