using System.Net.Http.Json;

namespace RCLasertag_api.Services
{
    public interface IJokeService
    {
        Task<string?> GetRandomJokeAsync();
    }

    // https://api-ninjas.com/api/jokes
    public class JokeService : IJokeService
    {
        private const string JokesUrl = "https://api.api-ninjas.com/v1/jokes";

        private readonly HttpClient _http;
        private readonly string? _apiKey;
        private readonly ILogger<JokeService> _logger;

        public JokeService(HttpClient http, IConfiguration config, ILogger<JokeService> logger)
        {
            _http = http;
            _apiKey = config["ApiNinjas:ApiKey"];
            _logger = logger;
        }

        public async Task<string?> GetRandomJokeAsync()
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                _logger.LogWarning("ApiNinjas:ApiKey er ikke sat - kan ikke hente jokes");
                return null;
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, JokesUrl);
                request.Headers.Add("X-Api-Key", _apiKey);

                using var response = await _http.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("API Ninjas svarede {Status}", (int)response.StatusCode);
                    return null;
                }

                var jokes = await response.Content.ReadFromJsonAsync<List<ApiNinjasJoke>>();
                return jokes?.FirstOrDefault()?.Joke;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _logger.LogWarning(ex, "Kunne ikke hente joke fra API Ninjas");
                return null;
            }
        }

        private record ApiNinjasJoke(string Joke);
    }
}
