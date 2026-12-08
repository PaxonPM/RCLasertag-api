using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Services;

namespace test
{
    public class JokesControllerTests
    {
        // Fake så testene ikke kalder API Ninjas over nettet
        private class FakeJokeService(string? joke) : IJokeService
        {
            public Task<string?> GetRandomJokeAsync() => Task.FromResult(joke);
        }

        [Fact]
        public async Task GetRandom_ServiceReturnsJoke_ReturnsOkWithJoke()
        {
            var controller = new JokesController(new FakeJokeService("Why did the truck cross the road?"));

            var result = await controller.GetRandom();

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var dto = Assert.IsType<JokeDto>(ok.Value);
            Assert.Equal("Why did the truck cross the road?", dto.Joke);
        }

        [Fact]
        public async Task GetRandom_ServiceReturnsNull_Returns503()
        {
            var controller = new JokesController(new FakeJokeService(null));

            var result = await controller.GetRandom();

            var status = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, status.StatusCode);
        }
    }
}
