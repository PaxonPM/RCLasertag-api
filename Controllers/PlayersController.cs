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
        public async Task<ActionResult<IEnumerable<PlayerProfileDto>>> GetAll()
        {
            var players = await _repo.GetAllAsync();
            return Ok(players.Select(PlayerProfileDto.FromPlayer));
        }

        // GET api/players/magictouch
        [HttpGet("{username}")]
        public async Task<ActionResult<PlayerProfileDto>> GetByUsername(string username)
        {
            var player = await _repo.GetByUsernameAsync(username);
            if (player == null) return NotFound();

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        // POST api/players
        [HttpPost]
        public async Task<ActionResult<PlayerProfileDto>> Register([FromBody] RegisterPlayerDto dto)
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

            return await _repo.AddAsync(player) switch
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
        public async Task<IActionResult> Remove(string username)
        {
            // Tjekkes før om spilleren findes, så almindelige spillere ikke kan bruge
            // endpointet til at finde ud af hvilke brugere der findes
            var caller = await _repo.GetByUsernameAsync(User.Identity?.Name ?? "");
            if (caller == null || !caller.IsAdmin)
                return StatusCode(StatusCodes.Status403Forbidden, "Kun administratorer kan fjerne brugere");

            var target = await _repo.GetByUsernameAsync(username);
            if (target == null) return NotFound();

            // Så man ikke ved et uheld fjerner sig selv og ender uden en administrator
            if (target.IsAdmin)
                return BadRequest("En administrator kan ikke fjernes");

            await _repo.RemoveAsync(target);

            return NoContent();
        }

        // PUT api/players/frederik/username
        // Body: { "newUsername": "Frederik2", "currentPassword": "..." }
        [HttpPut("{username}/username")]
        public async Task<ActionResult<PlayerProfileDto>> ChangeUsername(string username, [FromBody] ChangeUsernameDto dto)
        {
            var player = await _repo.GetByUsernameAsync(username);
            if (player == null) return NotFound();

            if (!PasswordHelper.Verify(player.PasswordHash, dto.CurrentPassword))
                return Unauthorized("Forkert password");

            if (Player.ReservedUsernames.Contains(dto.NewUsername, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Det brugernavn er reserveret");

            if (await _repo.RenameAsync(player, dto.NewUsername) == SavePlayerResult.UsernameTaken)
                return Conflict("Brugernavnet er allerede taget");

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        // PUT api/players/frederik/password
        // Body: { "currentPassword": "...", "newPassword": "..." }
        // Logger spilleren ud alle andre steder. Sendes et token med, bliver det login bevaret.
        [HttpPut("{username}/password")]
        public async Task<IActionResult> ChangePassword(
            string username,
            [FromBody] ChangePasswordDto dto,
            [FromHeader(Name = "Authorization")] string? authorization = null)
        {
            var player = await _repo.GetByUsernameAsync(username);
            if (player == null) return NotFound();

            if (!PasswordHelper.Verify(player.PasswordHash, dto.CurrentPassword))
                return Unauthorized("Forkert password");

            if (dto.NewPassword == dto.CurrentPassword)
                return BadRequest("Det nye password skal være forskelligt fra det nuværende");

            player.PasswordHash = PasswordHelper.Hash(dto.NewPassword);
            await _repo.UpdateAsync(player);
            await _sessions.RemoveAllAsync(player, exceptToken: BearerToken.Parse(authorization));

            return NoContent();
        }
    }
}
