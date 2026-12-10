using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RCLasertag_api.Services;

namespace test
{
    public class JokeServiceTests
    {
        // Svarer i stedet for API Ninjas, så testene ikke går på nettet
        private class FakeApiNinjas(HttpStatusCode status, string body) : HttpMessageHandler
        {
            public HttpRequestMessage? Request { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Request = request;
                return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
            }
        }

        private static JokeService CreateService(FakeApiNinjas apiNinjas, string apiKey)
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ApiNinjas:ApiKey"] = apiKey })
                .Build();
            return new JokeService(new HttpClient(apiNinjas), config, NullLogger<JokeService>.Instance);
        }

        [Fact]
        public async Task GetRandomJoke_WithKey_SendsKeyAndReturnsJoke()
        {
            var apiNinjas = new FakeApiNinjas(HttpStatusCode.OK, """[{ "joke": "Hvad sagde trucken?" }]""");

            var joke = await CreateService(apiNinjas, "test-key").GetRandomJokeAsync();

            Assert.Equal("Hvad sagde trucken?", joke);
            Assert.Equal("test-key", apiNinjas.Request!.Headers.GetValues("X-Api-Key").Single());
        }

        [Fact]
        public async Task GetRandomJoke_WithoutKey_DoesNotCallApiNinjas()
        {
            var apiNinjas = new FakeApiNinjas(HttpStatusCode.OK, "[]");

            Assert.Null(await CreateService(apiNinjas, "").GetRandomJokeAsync());
            Assert.Null(apiNinjas.Request);
        }

        [Theory]
        [InlineData(HttpStatusCode.Unauthorized, "")]
        [InlineData(HttpStatusCode.OK, "ikke json")]
        [InlineData(HttpStatusCode.OK, "[]")]
        public async Task GetRandomJoke_UnusableAnswer_ReturnsNull(HttpStatusCode status, string body)
        {
            var apiNinjas = new FakeApiNinjas(status, body);

            Assert.Null(await CreateService(apiNinjas, "test-key").GetRandomJokeAsync());
        }
    }
}
