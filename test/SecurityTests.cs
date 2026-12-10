using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using RCLasertag_api.Data;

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

            using var scope = Factory.Services.CreateScope();
            var player = scope.ServiceProvider.GetRequiredService<AppDbContext>().Players.Single(p => p.Username == "Magictouch");
            Assert.NotEmpty(player.PasswordHash);
            Assert.DoesNotContain("hemmelig1", player.PasswordHash);
        }

        private class FakeTime : TimeProvider
        {
            public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
            public override DateTimeOffset GetUtcNow() => Now;
        }

        [Fact]
        public async Task Login_ExpiresAfterSevenDays()
        {
            var time = new FakeTime();
            using var api = StartApi(time);
            var client = api.CreateClient();
            var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "frederik", password = Password });
            var token = (await ReadJson(login)).GetProperty("token").GetString();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            time.Now = time.Now.AddDays(7).AddMinutes(-1);
            var lastMinute = await client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "skull" });
            Assert.Equal(HttpStatusCode.OK, lastMinute.StatusCode);

            time.Now = time.Now.AddMinutes(1);
            var expired = await client.PutAsJsonAsync("/api/players/frederik/avatar", new { avatar = "crown" });
            Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        }

        // Browseren spørger først om lov (preflight), når frontenden sender DELETE med et token
        private Task<HttpResponseMessage> Preflight(string origin)
        {
            var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/players/dustqueen");
            preflight.Headers.Add("Origin", origin);
            preflight.Headers.Add("Access-Control-Request-Method", "DELETE");
            preflight.Headers.Add("Access-Control-Request-Headers", "authorization");

            return Client.SendAsync(preflight);
        }

        [Fact]
        public async Task Cors_AllowsOnlyTheFrontend()
        {
            var otherSite = await Preflight("https://en-anden-side.dk");
            Assert.False(otherSite.Headers.Contains("Access-Control-Allow-Origin"));

            var response = await Preflight("http://localhost:8080");
            Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
            Assert.Contains("DELETE", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
            Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
        }
    }
}
