using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace test
{
    // Ikke knyttet til én user story, men alvorligt, hvis det går i stykker
    public class SecurityTests : ApiTestBase
    {
        [Fact]
        public async Task ProtectedEndpoints_WithoutValidLogin_AreRejected()
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SetAvatar("frederik", "skull")).StatusCode);

            UseToken("ukendt-token");
            Assert.Equal(HttpStatusCode.Unauthorized, (await Client.DeleteAsync("/api/players/frederik")).StatusCode);
        }

        [Fact]
        public async Task Password_IsStoredAsHash()
        {
            await Client.PostAsJsonAsync("/api/players",
                new { username = "Magictouch", email = "magic@test.dk", password = "hemmelig1", truckName = "Iron Hammer" });

            var player = Factory.Services.GetRequiredService<IPlayersRepository>().GetByUsername("Magictouch")!;
            Assert.NotEmpty(player.PasswordHash);
            Assert.DoesNotContain("hemmelig1", player.PasswordHash);
        }

        private class FakeTime : TimeProvider
        {
            public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
            public override DateTimeOffset GetUtcNow() => Now;
        }

        [Fact]
        public void Login_ExpiresAfterSevenDays()
        {
            var time = new FakeTime();
            var sessions = new SessionStore(time);
            var token = sessions.Create("frederik");

            time.Now = time.Now.AddDays(7).AddMinutes(-1);
            Assert.Equal("frederik", sessions.GetUsername(token));

            time.Now = time.Now.AddMinutes(1);
            Assert.Null(sessions.GetUsername(token));
        }

        // Browseren spørger først om lov (preflight), når frontenden sender DELETE med et token
        [Fact]
        public async Task Cors_AllowsTheFrontendToSendToken()
        {
            using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/players/dustqueen");
            preflight.Headers.Add("Origin", "http://localhost:8080");
            preflight.Headers.Add("Access-Control-Request-Method", "DELETE");
            preflight.Headers.Add("Access-Control-Request-Headers", "authorization");

            var response = await Client.SendAsync(preflight);

            Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.Contains("DELETE", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
            Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
        }
    }
}
