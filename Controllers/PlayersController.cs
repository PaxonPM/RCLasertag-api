using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;
using RCLasertag_api.Services;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlayersController : ControllerBase
    {
        private readonly IPlayersRepository _repo;
        private readonly SessionStore _sessions;

        public PlayersController(IPlayersRepository repo, SessionStore sessions)
        {
            _repo = repo;
            _sessions = sessions;
        }

        // GET api/players
        [HttpGet]
        public ActionResult<IEnumerable<PlayerProfileDto>> GetAll()
        {
            return Ok(_repo.GetAll().Select(PlayerProfileDto.FromPlayer));
        }

        // GET api/players/magictouch
        [HttpGet("{username}")]
        public ActionResult<PlayerProfileDto> GetByUsername(string username)
        {
            var player = _repo.GetByUsername(username);
            if (player == null) return NotFound();

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        // POST api/players
        [HttpPost]
        public ActionResult<PlayerProfileDto> Register([FromBody] RegisterPlayerDto dto)
        {
            if (Player.ReservedUsernames.Contains(dto.Username, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Det brugernavn er reserveret");

            if (!Player.AvailableTrucks.Contains(dto.TruckName))
                return BadRequest("Ukendt truck");

            if (dto.Avatar != null && !Player.AvailableAvatars.Contains(dto.Avatar))
                return BadRequest("Ukendt ikon");

            var player = new Player
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = PasswordHelper.Hash(dto.Password),
                TruckName = dto.TruckName
            };
            if (dto.Avatar != null) player.Avatar = dto.Avatar;

            return _repo.Add(player) switch
            {
                SavePlayerResult.UsernameTaken => Conflict("Brugernavnet er allerede taget"),
                SavePlayerResult.EmailTaken => Conflict("Der findes allerede en spiller med den email"),
                _ => CreatedAtAction(nameof(GetByUsername),
                    new { username = player.Username },
                    PlayerProfileDto.FromPlayer(player))
            };
        }

        // DELETE api/players/spammer  (header: Authorization: Bearer <administratorens token>)
        // Kun administratorer kan fjerne brugere. Spilleren forsvinder fra leaderboardet,
        // kan ikke logge ind mere, og alle spillerens logins bliver ugyldige.
        [Authorize]
        [HttpDelete("{username}")]
        public IActionResult Remove(string username)
        {
            // Tjekkes før om spilleren findes, så almindelige spillere ikke kan bruge
            // endpointet til at finde ud af hvilke brugere der findes
            var caller = _repo.GetByUsername(User.Identity?.Name ?? "");
            if (caller == null || !caller.IsAdmin)
                return StatusCode(StatusCodes.Status403Forbidden, "Kun administratorer kan fjerne brugere");

            var target = _repo.GetByUsername(username);
            if (target == null) return NotFound();

            // Så man ikke ved et uheld fjerner sig selv og ender uden en administrator
            if (target.IsAdmin)
                return BadRequest("En administrator kan ikke fjernes");

            _repo.Remove(target.Username);
            _sessions.RemoveUser(target.Username);

            return NoContent();
        }

        // PUT api/players/frederik/username
        // Body: { "newUsername": "Frederik2", "currentPassword": "..." }
        [HttpPut("{username}/username")]
        public ActionResult<PlayerProfileDto> ChangeUsername(string username, [FromBody] ChangeUsernameDto dto)
        {
            var player = _repo.GetByUsername(username);
            if (player == null) return NotFound();

            if (!PasswordHelper.Verify(player.PasswordHash, dto.CurrentPassword))
                return Unauthorized("Forkert password");

            if (Player.ReservedUsernames.Contains(dto.NewUsername, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Det brugernavn er reserveret");

            var oldUsername = player.Username;
            if (_repo.Rename(player, dto.NewUsername) == SavePlayerResult.UsernameTaken)
                return Conflict("Brugernavnet er allerede taget");

            _sessions.RenameUser(oldUsername, player.Username);

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        // PUT api/players/frederik/password
        // Body: { "currentPassword": "...", "newPassword": "..." }
        // Logger spilleren ud alle andre steder. Sendes et token med, bliver det login bevaret.
        [HttpPut("{username}/password")]
        public IActionResult ChangePassword(
            string username,
            [FromBody] ChangePasswordDto dto,
            [FromHeader(Name = "Authorization")] string? authorization = null)
        {
            var player = _repo.GetByUsername(username);
            if (player == null) return NotFound();

            if (!PasswordHelper.Verify(player.PasswordHash, dto.CurrentPassword))
                return Unauthorized("Forkert password");

            if (dto.NewPassword == dto.CurrentPassword)
                return BadRequest("Det nye password skal være forskelligt fra det nuværende");

            player.PasswordHash = PasswordHelper.Hash(dto.NewPassword);
            _repo.Update(player);
            _sessions.RemoveUser(player.Username, exceptToken: BearerToken.Parse(authorization));

            return NoContent();
        }
    }
}
