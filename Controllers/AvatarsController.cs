using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api")]
    public class AvatarsController : ControllerBase
    {
        private readonly IPlayersRepository _repo;

        public AvatarsController(IPlayersRepository repo)
        {
            _repo = repo;
        }

        // GET api/avatars
        [HttpGet("avatars")]
        public ActionResult<IEnumerable<string>> GetAll() => Ok(Player.AvailableAvatars);

        // PUT api/players/frederik/avatar
        [Authorize]
        [HttpPut("players/{username}/avatar")]
        public async Task<ActionResult<PlayerProfileDto>> SetAvatar(string username, [FromBody] SetAvatarDto dto)
        {
            if (!string.Equals(User.Identity?.Name, username, StringComparison.OrdinalIgnoreCase))
                return StatusCode(StatusCodes.Status403Forbidden, "Du kan kun ændre dit eget ikon");

            if (!Player.AvailableAvatars.Contains(dto.Avatar))
                return BadRequest("Ukendt ikon");

            var player = await _repo.GetByUsernameAsync(username);
            if (player == null) return NotFound();

            player.Avatar = dto.Avatar;
            await _repo.UpdateAsync(player);

            return Ok(PlayerProfileDto.FromPlayer(player));
        }
    }
}