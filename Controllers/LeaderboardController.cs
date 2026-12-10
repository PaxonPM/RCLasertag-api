using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LeaderboardController : ControllerBase
    {
        private readonly IPlayersRepository _repo;

        public LeaderboardController(IPlayersRepository repo)
        {
            _repo = repo;
        }

        [EndpointSummary("Hent ranglisten")]
        [EndpointDescription("Flest sejre først. Ved lighed kommer den med færrest nederlag først.")]
        [ProducesResponseType<IEnumerable<PlayerProfileDto>>(200, Description = "Alle spillere i rækkefølge")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PlayerProfileDto>>> GetLeaderboard()
        {
            var players = await _repo.GetAllAsync();

            return Ok(players
                .OrderByDescending(player => player.Wins)
                .ThenBy(player => player.Losses)
                .ThenBy(player => player.Username)
                .Select(PlayerProfileDto.FromPlayer));
        }
    }
}
