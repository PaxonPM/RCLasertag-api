using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using RCLasertag_api.Repositories;

namespace test
{
    // Testene sender rigtige HTTP-kald til API'en, ligesom frontenden og Pi 1 gør.
    // xUnit laver en ny instans pr. test, så hver test får sin egen API med friske data.
    public abstract class ApiTestBase : IDisposable
    {
        protected const string Password = PlayersRepository.SeedPassword;

        protected readonly WebApplicationFactory<Program> Factory = new();
        protected readonly HttpClient Client;

        protected ApiTestBase()
        {
            Client = Factory.CreateClient();
        }

        protected static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
            await response.Content.ReadFromJsonAsync<JsonElement>();

        protected Task<JsonElement> Get(string url) => Client.GetFromJsonAsync<JsonElement>(url);

        protected Task<HttpResponseMessage> Login(string username, string password = Password) =>
            Client.PostAsJsonAsync("/api/auth/login", new { username, password });

        // Logger ind og sender tokenet med i de næste kald
        protected async Task<string> LogInAs(string username)
        {
            var response = await Login(username);
            response.EnsureSuccessStatusCode();
            var token = (await ReadJson(response)).GetProperty("token").GetString()!;
            UseToken(token);
            return token;
        }

        protected void UseToken(string token) =>
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        protected Task<HttpResponseMessage> SetAvatar(string username, string avatar) =>
            Client.PutAsJsonAsync($"/api/players/{username}/avatar", new { avatar });

        public void Dispose()
        {
            Client.Dispose();
            Factory.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
