using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;
using RCLasertag_api.Services;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        public const string WrongCredentialsMessage = "Forkert brugernavn eller adgangskode";

        private readonly IPlayersRepository _repo;
        private readonly SessionStore _sessions;

        public AuthController(IPlayersRepository repo, SessionStore sessions)
        {
            _repo = repo;
            _sessions = sessions;
        }

        [EndpointSummary("Log ind")]
        [EndpointDescription("Svaret indeholder et token, der skal sendes med som Bearer-token i kald, der kræver login. Det udløber efter 7 dage.")]
        [ProducesResponseType<LoginResponseDto>(200, Description = "Logget ind")]
        [ProducesResponseType<ValidationProblemDetails>(400, Description = "Brugernavn eller adgangskode mangler")]
        [ProducesResponseType<string>(401, Description = "Forkert brugernavn eller adgangskode")]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginDto dto)
        {
            var player = await _repo.GetByUsernameAsync(dto.Username);
            if (player == null || !PasswordHelper.Verify(player.PasswordHash, dto.Password))
                return Unauthorized(WrongCredentialsMessage);

            return Ok(new LoginResponseDto
            {
                Token = await _sessions.CreateAsync(player),
                Username = player.Username,
                Email = player.Email,
                IsAdmin = player.IsAdmin
            });
        }

        [EndpointSummary("Log ud")]
        [EndpointDescription("Gør det medsendte token ugyldigt.")]
        [ProducesResponseType(204, Description = "Logget ud, også hvis tokenet var ukendt")]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromHeader(Name = "Authorization")] string? authorization)
        {
            var token = BearerToken.Parse(authorization);
            if (token != null) await _sessions.RemoveAsync(token);

            return NoContent();
        }
    }
}
