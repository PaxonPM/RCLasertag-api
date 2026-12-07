using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api")]
    public class AvatarsController : ControllerBase
    {
        private readonly IPlayersRepository _repo;
        private readonly SessionStore _sessions;

        public AvatarsController(IPlayersRepository repo, SessionStore sessions)
        {
            _repo = repo;
            _sessions = sessions;
        }

        // GET api/avatars
        [HttpGet("avatars")]
        public ActionResult<IEnumerable<string>> GetAll() => Ok(Player.AvailableAvatars);

        // PUT api/players/frederik/avatar  (header: Authorization: Bearer <token>)
        // Man kan kun vælge ikon til sin egen profil. Der er bevidst ingen upload -
        // kun de faste ikoner fra GET api/avatars.
        [HttpPut("players/{username}/avatar")]
        public ActionResult<PlayerProfileDto> SetAvatar(
            string username,
            [FromBody] SetAvatarDto dto,
            [FromHeader(Name = "Authorization")] string? authorization)
        {
            var token = BearerToken.Parse(authorization);
            var loggedInAs = token == null ? null : _sessions.GetUsername(token);

            if (loggedInAs == null)
                return Unauthorized("Du skal være logget ind");

            if (!loggedInAs.Equals(username, StringComparison.OrdinalIgnoreCase))
                return StatusCode(StatusCodes.Status403Forbidden, "Du kan kun ændre dit eget ikon");

            if (!Player.AvailableAvatars.Contains(dto.Avatar))
                return BadRequest("Ukendt ikon");

            if (!_repo.SetAvatar(loggedInAs, dto.Avatar))
                return NotFound();

            return Ok(PlayerProfileDto.FromPlayer(_repo.GetByUsername(loggedInAs)!));
        }
    }
}
