using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Services;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JokesController : ControllerBase
    {
        private readonly IJokeService _jokes;

        public JokesController(IJokeService jokes)
        {
            _jokes = jokes;
        }

        [EndpointSummary("Hent en tilfældig joke")]
        [EndpointDescription("Hentes fra API Ninjas.")]
        [ProducesResponseType<JokeDto>(200, Description = "En joke på engelsk")]
        [ProducesResponseType<string>(503, Description = "API Ninjas svarer ikke, eller nøglen mangler")]
        [HttpGet]
        public async Task<ActionResult<JokeDto>> GetRandom()
        {
            var joke = await _jokes.GetRandomJokeAsync();

            if (joke == null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Kunne ikke hente en joke lige nu");

            return Ok(new JokeDto { Joke = joke });
        }
    }
}
