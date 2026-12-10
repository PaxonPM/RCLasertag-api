using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using RCLasertag_api.Repositories;

namespace test
{
    // Sender rigtige HTTP-kald gennem hele API'en, så routing, validering, JSON-feltnavne og CORS
    // også testes. Det er den kontrakt, frontenden og Pi 1 er afhængige af.
    public class ApiContractTests : IDisposable
    {
        // Ny API pr. test, så testene ikke deler spillere og kampe
        private readonly WebApplicationFactory<Program> _factory = new();
        private readonly HttpClient _client;

        public ApiContractTests()
        {
            _client = _factory.CreateClient();
        }

        public void Dispose()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
            await response.Content.ReadFromJsonAsync<JsonElement>();

        private async Task<JsonElement> Login(string username)
        {
            var response = await _client.PostAsJsonAsync("/api/auth/login",
                new { username, password = PlayersRepository.SeedPassword });
            response.EnsureSuccessStatusCode();
            return await ReadJson(response);
        }

        private async Task UseTokenFor(string username)
        {
            var token = (await Login(username)).GetProperty("token").GetString();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        [Fact]
        public async Task Login_ReturnsTheFieldsTheFrontendStores()
        {
            var session = await Login("frederik");

            Assert.False(string.IsNullOrEmpty(session.GetProperty("token").GetString()));
            Assert.Equal("frederik", session.GetProperty("username").GetString());
            Assert.Equal("frederik@torquewars.dk", session.GetProperty("email").GetString());
            Assert.False(session.GetProperty("isAdmin").GetBoolean());
        }

        [Theory]
        [InlineData("ugyldigt navn!", "ny@test.dk", "hemmelig1", "Username")]
        [InlineData("nyspiller", "ikke-en-email", "hemmelig1", "Email")]
        [InlineData("nyspiller", "ny@test.dk", "123", "Password")]
        public async Task Register_InvalidField_ReturnsErrorForThatField(string username, string email, string password, string field)
        {
            var response = await _client.PostAsJsonAsync("/api/players",
                new { username, email, password, truckName = "Iron Hammer" });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var errors = (await ReadJson(response)).GetProperty("errors");
            Assert.Equal(field, Assert.Single(errors.EnumerateObject()).Name);
        }

        [Fact]
        public async Task SetAvatar_RequiresTokenFromLogin()
        {
            var withoutToken = await _client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });
            Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);

            await UseTokenFor("frederik");
            var withToken = await _client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });

            Assert.Equal(HttpStatusCode.OK, withToken.StatusCode);
            Assert.Equal("skull", (await ReadJson(withToken)).GetProperty("avatar").GetString());
        }

        [Theory]
        [InlineData("PUT", "/api/players/frederik/avatar", null)]
        [InlineData("PUT", "/api/players/frederik/avatar", "Bearer ukendt-token")]
        [InlineData("PUT", "/api/players/frederik/avatar", "Basic abc")]
        [InlineData("DELETE", "/api/players/frederik", null)]
        [InlineData("DELETE", "/api/players/frederik", "Bearer ukendt-token")]
        [InlineData("DELETE", "/api/players/frederik", "Basic abc")]
        public async Task ProtectedEndpoint_NotLoggedIn_ReturnsUnauthorized(string method, string url, string? authorization)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            request.Headers.Add("Origin", "http://localhost:8080");
            if (authorization != null) request.Headers.TryAddWithoutValidation("Authorization", authorization);
            if (method == "PUT") request.Content = JsonContent.Create(new { avatar = "skull" });

            var response = await _client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("Du skal være logget ind", await response.Content.ReadAsStringAsync());
            // Uden CORS-header kan frontenden ikke se, at svaret er 401
            Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
            // Spilleren findes stadig
            Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync("/api/players/frederik")).StatusCode);
        }

        [Fact]
        public async Task ChangePassword_LogsOutOtherSessionsButKeepsTheCurrentOne()
        {
            var otherToken = (await Login("frederik")).GetProperty("token").GetString();
            await UseTokenFor("frederik");

            var change = await _client.PutAsJsonAsync("/api/players/frederik/password",
                new { currentPassword = PlayersRepository.SeedPassword, newPassword = "nytpassword" });
            Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

            var current = await _client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });
            Assert.Equal(HttpStatusCode.OK, current.StatusCode);

            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", otherToken);
            var other = await _client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "crown" });
            Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
        }

        [Fact]
        public async Task Logout_MakesTokenInvalid()
        {
            await UseTokenFor("frederik");

            var logout = await _client.PostAsync("/api/auth/logout", null);
            var afterLogout = await _client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });

            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        }

        [Fact]
        public async Task RemovePlayer_OnlyAllowedForAdministrator()
        {
            await UseTokenFor("frederik");
            var asPlayer = await _client.DeleteAsync("/api/players/dustqueen");
            Assert.Equal(HttpStatusCode.Forbidden, asPlayer.StatusCode);

            await UseTokenFor("RubberDuck");
            var asAdmin = await _client.DeleteAsync("/api/players/dustqueen");
            Assert.Equal(HttpStatusCode.NoContent, asAdmin.StatusCode);

            var profile = await _client.GetAsync("/api/players/dustqueen");
            Assert.Equal(HttpStatusCode.NotFound, profile.StatusCode);
        }

        // Samme kald i samme rækkefølge som ApiReporter i hp_game.py
        [Fact]
        public async Task Match_PlayedThroughByPi_EndsWithWinnerAndStats()
        {
            var created = await _client.PostAsJsonAsync("/api/matches",
                new { inviterUsername = "frederik", opponentUsername = "dustqueen" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var matchId = (await ReadJson(created)).GetProperty("id").GetInt32();

            var active = await _client.GetFromJsonAsync<JsonElement>("/api/matches/active");
            Assert.Equal(matchId, active.GetProperty("id").GetInt32());

            await ReportState("COUNTDOWN", 10, 10, null, expectedStatus: "Countdown");
            await ReportState("PLAYING", 7, 10, null, expectedStatus: "Playing");
            await ReportState("RESULT", 7, 0, 1, expectedStatus: "Finished");

            var match = await _client.GetFromJsonAsync<JsonElement>($"/api/matches/{matchId}");
            Assert.Equal("frederik", match.GetProperty("winner").GetString());
            Assert.Equal(10, match.GetProperty("maxHp").GetInt32());

            // frederik starter med 14 sejre og 212 træffere
            var winner = await _client.GetFromJsonAsync<JsonElement>("/api/players/frederik");
            Assert.Equal(15, winner.GetProperty("wins").GetInt32());
            Assert.Equal(222, winner.GetProperty("hitsLanded").GetInt32());

            var noLongerActive = await _client.GetAsync("/api/matches/active");
            Assert.Equal(HttpStatusCode.NotFound, noLongerActive.StatusCode);
        }

        private async Task ReportState(string phase, int hp1, int hp2, int? winner, string expectedStatus)
        {
            var response = await _client.PostAsJsonAsync("/api/matches/active/state",
                new { round = 1, phase, hp1, hp2, winner, maxHp = 10 });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var match = await ReadJson(response);
            Assert.Equal(expectedStatus, match.GetProperty("status").GetString());
            Assert.Equal(hp1, match.GetProperty("player1").GetProperty("hp").GetInt32());
            Assert.Equal(hp2, match.GetProperty("player2").GetProperty("hp").GetInt32());
        }

        // Browseren spørger først om lov (preflight), når frontenden sender DELETE med et token
        [Fact]
        public async Task Cors_AllowsDeleteWithTokenFromTheFrontend()
        {
            using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/players/dustqueen");
            preflight.Headers.Add("Origin", "http://localhost:8080");
            preflight.Headers.Add("Access-Control-Request-Method", "DELETE");
            preflight.Headers.Add("Access-Control-Request-Headers", "authorization");

            var response = await _client.SendAsync(preflight);

            Assert.True(response.IsSuccessStatusCode);
            Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.Contains("DELETE", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
            Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
        }
    }
}
