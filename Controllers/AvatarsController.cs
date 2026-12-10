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

        [EndpointSummary("Hent de ikoner, man kan vælge")]
        [ProducesResponseType<IEnumerable<string>>(200, Description = "Liste med ikonernes id")]
        [HttpGet("avatars")]
        public ActionResult<IEnumerable<string>> GetAll() => Ok(Player.AvailableAvatars);

        [EndpointSummary("Skift profilikon")]
        [EndpointDescription("Man kan kun skifte sit eget ikon.")]
        [ProducesResponseType<PlayerProfileDto>(200, Description = "Den opdaterede profil")]
        [ProducesResponseType<string>(400, Description = "Ikonet findes ikke")]
        [ProducesResponseType<string>(401, Description = "Ikke logget ind")]
        [ProducesResponseType<string>(403, Description = "En anden spillers profil")]
        [ProducesResponseType(404, Description = "Spilleren findes ikke")]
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