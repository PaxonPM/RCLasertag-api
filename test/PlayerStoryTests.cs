using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RCLasertag_api.Services;

namespace test
{
    // User stories om spillere, login og profil
    public class PlayerStoryTests : ApiTestBase
    {
        private Task<HttpResponseMessage> Register(string username, string email, string password) =>
            Client.PostAsJsonAsync("/api/players", new { username, email, password, truckName = "Iron Hammer" });

        [Fact]
        public async Task US4_Register_CreatesProfileThatCanLogIn()
        {
            var response = await Register("Magictouch", "magic@test.dk", "hemmelig1");

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var profile = await Get("/api/players/Magictouch");
            Assert.Equal("Iron Hammer", profile.GetProperty("truckName").GetString());
            Assert.Equal(HttpStatusCode.OK, (await Login("Magictouch", "hemmelig1")).StatusCode);
        }

        [Fact]
        public async Task US4_Register_InvalidFields_ReturnsAnErrorForEachField()
        {
            var response = await Register("ugyldigt navn!", "ikke-en-email", "123");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var fields = (await ReadJson(response)).GetProperty("errors").EnumerateObject().Select(e => e.Name);
            Assert.Equal(["Email", "Password", "Username"], fields.Order());
        }

        [Fact]
        public async Task US4_Register_TakenUsername_IsRejected()
        {
            var response = await Register("FREDERIK", "ny@test.dk", "hemmelig1");

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task US4_Register_SameUsernameAtTheSameTime_OnlyOneSucceeds()
        {
            var responses = await Task.WhenAll(Enumerable.Range(1, 8)
                .Select(i => Register("racer", $"racer{i}@test.dk", "hemmelig1")));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        }

        [Fact]
        public async Task US5_Login_ReturnsTokenAndPlayer()
        {
            var session = await ReadJson(await Login("frederik"));

            Assert.False(string.IsNullOrEmpty(session.GetProperty("token").GetString()));
            Assert.Equal("frederik", session.GetProperty("username").GetString());
            Assert.Equal("frederik@torquewars.dk", session.GetProperty("email").GetString());
            Assert.False(session.GetProperty("isAdmin").GetBoolean());
        }

        [Fact]
        public async Task US5_Login_WrongPassword_IsRejected()
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login("frederik", "forkert")).StatusCode);
        }

        [Fact]
        public async Task US5_Login_StillWorksAfterRestart()
        {
            await LogInAs("frederik");

            using var restartedApi = StartApi();
            var client = restartedApi.CreateClient();
            client.DefaultRequestHeaders.Authorization = Client.DefaultRequestHeaders.Authorization;
            var response = await client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task US6_Logout_MakesTokenInvalid()
        {
            await LogInAs("frederik");

            await Client.PostAsync("/api/auth/logout", null);

            Assert.Equal(HttpStatusCode.Unauthorized, (await SetAvatar("frederik", "skull")).StatusCode);
        }

        [Fact]
        public async Task US12_Leaderboard_MostWinsFirst()
        {
            var players = (await Get("/api/leaderboard")).EnumerateArray().ToList();

            var wins = players.Select(p => p.GetProperty("wins").GetInt32()).ToList();
            Assert.NotEmpty(wins);
            Assert.Equal(wins.OrderDescending(), wins);
        }

        [Theory]
        [InlineData("Hvad sagde trucken?", HttpStatusCode.OK)]
        [InlineData(null, HttpStatusCode.ServiceUnavailable)] // API Ninjas svarer ikke
        public async Task US14_Joke_IsReturnedWhenAvailable(string? joke, HttpStatusCode expected)
        {
            using var factory = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(
                services => services.AddSingleton<IJokeService>(new FakeJokeService(joke))));

            var response = await factory.CreateClient().GetAsync("/api/jokes");

            Assert.Equal(expected, response.StatusCode);
            if (joke != null) Assert.Equal(joke, (await ReadJson(response)).GetProperty("joke").GetString());
        }

        // Så testen ikke kalder API Ninjas over nettet
        private class FakeJokeService(string? joke) : IJokeService
        {
            public Task<string?> GetRandomJokeAsync() => Task.FromResult(joke);
        }

        [Fact]
        public async Task US17_Profile_ShowsStatistics()
        {
            var profile = await Get("/api/players/frederik"); // 14 sejre, 6 nederlag, 212 træffere

            Assert.Equal(20, profile.GetProperty("matchesPlayed").GetInt32());
            Assert.Equal(70, profile.GetProperty("winRate").GetDouble());
            Assert.Equal(1824, profile.GetProperty("score").GetInt32());
        }

        [Fact]
        public async Task US18_Avatar_CanBeChangedOnOwnProfileOnly()
        {
            await LogInAs("frederik");

            Assert.Equal(HttpStatusCode.OK, (await SetAvatar("frederik", "skull")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await SetAvatar("dustqueen", "skull")).StatusCode);
            Assert.Equal("skull", (await Get("/api/players/frederik")).GetProperty("avatar").GetString());
        }

        [Fact]
        public async Task US19_ChangeUsername_MovesProfileAndLogin()
        {
            var response = await Client.PutAsJsonAsync("/api/players/frederik/username",
                new { newUsername = "Frederik_RC", currentPassword = Password });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Login("Frederik_RC")).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/api/players/frederik")).StatusCode);
        }

        [Theory]
        [InlineData("dustqueen", Password, HttpStatusCode.Conflict)]
        [InlineData("Frederik_RC", "forkert", HttpStatusCode.Unauthorized)]
        public async Task US19_ChangeUsername_TakenNameOrWrongPassword_IsRejected(string newUsername, string currentPassword, HttpStatusCode expected)
        {
            var response = await Client.PutAsJsonAsync("/api/players/frederik/username", new { newUsername, currentPassword });

            Assert.Equal(expected, response.StatusCode);
        }

        [Fact]
        public async Task US20_ChangePassword_NewPasswordWorksAndOtherLoginsEnd()
        {
            var otherLogin = await LogInAs("frederik");
            await LogInAs("frederik");

            var response = await Client.PutAsJsonAsync("/api/players/frederik/password",
                new { currentPassword = Password, newPassword = "nytpassword" });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Login("frederik", "nytpassword")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login("frederik", Password)).StatusCode);

            Assert.Equal(HttpStatusCode.OK, (await SetAvatar("frederik", "skull")).StatusCode);
            UseToken(otherLogin);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SetAvatar("frederik", "crown")).StatusCode);
        }

        [Fact]
        public async Task US20_ChangePassword_WrongCurrentPassword_IsRejected()
        {
            var response = await Client.PutAsJsonAsync("/api/players/frederik/password",
                new { currentPassword = "forkert", newPassword = "nytpassword" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task US25_RemovePlayer_AsAdministrator_PlayerIsGoneEverywhere()
        {
            var removedPlayersToken = await LogInAs("dustqueen");
            await LogInAs("RubberDuck");

            var response = await Client.DeleteAsync("/api/players/dustqueen");

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var leaderboard = (await Get("/api/leaderboard")).EnumerateArray();
            Assert.DoesNotContain(leaderboard, p => p.GetProperty("username").GetString() == "dustqueen");
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login("dustqueen")).StatusCode);
            UseToken(removedPlayersToken);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SetAvatar("dustqueen", "skull")).StatusCode);
        }

        [Fact]
        public async Task US25_RemovePlayer_AsRegularPlayer_IsForbidden()
        {
            await LogInAs("frederik");

            Assert.Equal(HttpStatusCode.Forbidden, (await Client.DeleteAsync("/api/players/dustqueen")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/api/players/dustqueen")).StatusCode);
        }
    }
}
