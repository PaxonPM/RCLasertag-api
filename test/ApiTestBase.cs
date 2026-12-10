using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RCLasertag_api.Data;
using RCLasertag_api.MockData;
using RCLasertag_api.Models;

namespace test
{
    // Testene sender rigtige HTTP-kald til API'en, ligesom frontenden og Pi 1 gør.
    // xUnit laver en ny instans pr. test, så hver test får sin egen database med friske data.
    // Testene bruger SQLite i hukommelsen, så de er hurtige og kan køre uden SQL Server.
    public abstract class ApiTestBase : IDisposable
    {
        protected const string Password = MockPlayers.Password;

        private readonly string _connectionString = $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        private readonly SqliteConnection _keepDatabaseAlive;

        protected readonly WebApplicationFactory<Program> Factory;
        protected readonly HttpClient Client;

        protected ApiTestBase()
        {
            _keepDatabaseAlive = new SqliteConnection(_connectionString);
            _keepDatabaseAlive.Open();

            Factory = StartApi();
            Client = Factory.CreateClient();
        }

        // Kaldes den igen, svarer det til en genstart: ny API, samme database
        protected WebApplicationFactory<Program> StartApi(TimeProvider? time = null)
        {
            var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
                .UseEnvironment("Testing")
                .UseSetting("FrontendUrl", "http://localhost:8080")
                .ConfigureTestServices(services =>
                {
                    services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                    services.AddDbContext<AppDbContext>(options => options
                        .UseSqlite(_connectionString)
                        .ReplaceService<IModelCustomizer, IgnoreCaseLikeSqlServer>());
                    if (time != null) services.AddSingleton(time);
                }));

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
            MockPlayers.AddIfEmpty(db);
            return factory;
        }

        // SQLite skelner mellem store og små bogstaver. Det gør SQL Server ikke.
        private class IgnoreCaseLikeSqlServer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
        {
            public override void Customize(ModelBuilder model, DbContext context)
            {
                base.Customize(model, context);
                model.Entity<Player>().Property(p => p.Username).UseCollation("NOCASE");
                model.Entity<Player>().Property(p => p.Email).UseCollation("NOCASE");
            }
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
            _keepDatabaseAlive.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
