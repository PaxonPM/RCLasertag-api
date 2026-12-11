using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
using Microsoft.AspNetCore.Authorization;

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

        [EndpointSummary("Nulstil ranglisten")]
        [EndpointDescription("Kun for administratorer. Alle spilleres sejre, nederlag og træffere sættes til 0. Spillere, logins og kampe bevares.")]
        [ProducesResponseType(204, Description = "Ranglisten er nulstillet")]
        [ProducesResponseType<string>(401, Description = "Ikke logget ind")]
        [ProducesResponseType<string>(403, Description = "Ikke administrator")]
        [Authorize]
        [HttpDelete]
        public async Task<IActionResult> Reset()
        {
            var caller = await _repo.GetByUsernameAsync(User.Identity?.Name ?? "");
            if (caller == null || !caller.IsAdmin)
                return StatusCode(StatusCodes.Status403Forbidden, "Kun administratorer kan nulstille ranglisten");

            await _repo.ResetStatsAsync();

            return NoContent();
        }
    }
}
