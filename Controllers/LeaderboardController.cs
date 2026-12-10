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

        [HttpGet]
        public ActionResult<IEnumerable<PlayerProfileDto>> GetLeaderboard()
        {
            return Ok(_repo.GetAll()
                .OrderByDescending(player => player.Wins)
                .ThenBy(player => player.Losses)
                .ThenBy(player => player.Username)
                .Select(PlayerProfileDto.FromPlayer));
        }
    }
}
