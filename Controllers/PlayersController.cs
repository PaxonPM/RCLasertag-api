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
        private readonly IMatchesRepository _matches;
        private readonly SessionStore _sessions;

        public PlayersController(IPlayersRepository repo, IMatchesRepository matches, SessionStore sessions)
        {
            _repo = repo;
            _matches = matches;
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
        // [ApiController] returnerer automatisk 400 hvis DataAnnotations i DTO'en fejler
        [HttpPost]
        public ActionResult<PlayerProfileDto> Register([FromBody] RegisterPlayerDto dto)
        {
            if (Player.ReservedUsernames.Contains(dto.Username, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Det brugernavn er reserveret");

            if (!Player.AvailableTrucks.Contains(dto.TruckName))
                return BadRequest("Ukendt truck");

            if (dto.Avatar != null && !Player.AvailableAvatars.Contains(dto.Avatar))
                return BadRequest("Ukendt ikon");

            if (_repo.UsernameExists(dto.Username))
                return Conflict("Brugernavnet er allerede taget");

            if (_repo.EmailExists(dto.Email))
                return Conflict("Der findes allerede en spiller med den email");

            var newPlayer = new Player
            {
                Username = dto.Username,
                Email = dto.Email,
                TruckName = dto.TruckName
            };
            if (dto.Avatar != null) newPlayer.Avatar = dto.Avatar;

            var player = _repo.Add(newPlayer, dto.Password);

            return CreatedAtAction(nameof(GetByUsername),
                new { username = player.Username },
                PlayerProfileDto.FromPlayer(player));
        }

        // DELETE api/players/spammer  (header: Authorization: Bearer <administratorens token>)
        // Kun administratorer kan fjerne brugere. Spilleren forsvinder fra leaderboardet,
        // kan ikke logge ind mere, og alle spillerens logins bliver ugyldige.
        [HttpDelete("{username}")]
        public IActionResult Remove(string username, [FromHeader(Name = "Authorization")] string? authorization)
        {
            var token = BearerToken.Parse(authorization);
            var loggedInAs = token == null ? null : _sessions.GetUsername(token);

            if (loggedInAs == null)
                return Unauthorized("Du skal være logget ind");

            // Tjekkes før om spilleren findes, så almindelige spillere ikke kan bruge
            // endpointet til at finde ud af hvilke brugere der findes
            var caller = _repo.GetByUsername(loggedInAs);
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

            // Det er ok at "tage" sit eget navn, fx frederik -> Frederik (kun store/små bogstaver ændres)
            var existing = _repo.GetByUsername(dto.NewUsername);
            if (existing != null && existing.Id != player.Id)
                return Conflict("Brugernavnet er allerede taget");

            var oldUsername = player.Username;
            player.Username = dto.NewUsername;
            _repo.Update(player);

            // Kampe peger på spillere via brugernavn, så de skal følge med
            _matches.RenamePlayer(oldUsername, player.Username);

            // ...og det samme gør spillerens logins
            _sessions.RenameUser(oldUsername, player.Username);

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        // PUT api/players/frederik/password
        // Body: { "currentPassword": "...", "newPassword": "..." }
        [HttpPut("{username}/password")]
        public IActionResult ChangePassword(string username, [FromBody] ChangePasswordDto dto)
        {
            var player = _repo.GetByUsername(username);
            if (player == null) return NotFound();

            if (!PasswordHelper.Verify(player.PasswordHash, dto.CurrentPassword))
                return Unauthorized("Forkert password");

            if (dto.NewPassword == dto.CurrentPassword)
                return BadRequest("Det nye password skal være forskelligt fra det nuværende");

            player.PasswordHash = PasswordHelper.Hash(dto.NewPassword);
            _repo.Update(player);

            return NoContent();
        }
    }
}
