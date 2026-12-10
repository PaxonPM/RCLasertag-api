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

        [EndpointSummary("Hent alle spillere")]
        [EndpointDescription("Ældste spiller først.")]
        [ProducesResponseType<IEnumerable<PlayerProfileDto>>(200, Description = "Alle spillere")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PlayerProfileDto>>> GetAll()
        {
            var players = await _repo.GetAllAsync();
            return Ok(players.Select(PlayerProfileDto.FromPlayer));
        }

        [EndpointSummary("Hent en spillers profil")]
        [EndpointDescription("Der skelnes ikke mellem store og små bogstaver i brugernavnet.")]
        [ProducesResponseType<PlayerProfileDto>(200, Description = "Profil og statistik")]
        [ProducesResponseType(404, Description = "Spilleren findes ikke")]
        [HttpGet("{username}")]
        public async Task<ActionResult<PlayerProfileDto>> GetByUsername(string username)
        {
            var player = await _repo.GetByUsernameAsync(username);
            if (player == null) return NotFound();

            return Ok(PlayerProfileDto.FromPlayer(player));
        }

        [EndpointSummary("Opret en spiller")]
        [EndpointDescription("Brugernavn: 3-20 tegn (bogstaver, tal, _ og -). Adgangskode: mindst 6 tegn. Avatar er valgfri.")]
        [ProducesResponseType<PlayerProfileDto>(201, Description = "Spilleren er oprettet")]
        [ProducesResponseType<ValidationProblemDetails>(400, Description = "Et felt er ugyldigt, eller brugernavnet er reserveret")]
        [ProducesResponseType<string>(409, Description = "Brugernavnet eller emailen er allerede i brug")]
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

        [EndpointSummary("Fjern en spiller")]
        [EndpointDescription("Kun for administratorer. Spilleren forsvinder fra ranglisten og bliver logget ud. Spillerens kampe bevares.")]
        [ProducesResponseType(204, Description = "Spilleren er fjernet")]
        [ProducesResponseType<string>(400, Description = "En administrator kan ikke fjernes")]
        [ProducesResponseType<string>(401, Description = "Ikke logget ind")]
        [ProducesResponseType<string>(403, Description = "Ikke administrator")]
        [ProducesResponseType(404, Description = "Spilleren findes ikke")]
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

        [EndpointSummary("Skift brugernavn")]
        [EndpointDescription("Kræver den nuværende adgangskode.")]
        [ProducesResponseType<PlayerProfileDto>(200, Description = "Den opdaterede profil")]
        [ProducesResponseType<ValidationProblemDetails>(400, Description = "Brugernavnet er ugyldigt eller reserveret")]
        [ProducesResponseType<string>(401, Description = "Forkert adgangskode")]
        [ProducesResponseType(404, Description = "Spilleren findes ikke")]
        [ProducesResponseType<string>(409, Description = "Brugernavnet er allerede taget")]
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

        [EndpointSummary("Skift adgangskode")]
        [EndpointDescription("Kræver den nuværende adgangskode. Spilleren bliver logget ud alle andre steder. Sendes et token med, bliver det login bevaret.")]
        [ProducesResponseType(204, Description = "Adgangskoden er skiftet")]
        [ProducesResponseType<ValidationProblemDetails>(400, Description = "Den nye adgangskode er ugyldig eller den samme som før")]
        [ProducesResponseType<string>(401, Description = "Forkert adgangskode")]
        [ProducesResponseType(404, Description = "Spilleren findes ikke")]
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
