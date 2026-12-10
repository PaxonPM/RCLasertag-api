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

        // POST api/auth/login
        [HttpPost("login")]
        public ActionResult<LoginResponseDto> Login([FromBody] LoginDto dto)
        {
            var player = _repo.GetByUsername(dto.Username);
            if (player == null || !PasswordHelper.Verify(player.PasswordHash, dto.Password))
                return Unauthorized(WrongCredentialsMessage);

            return Ok(new LoginResponseDto
            {
                Token = _sessions.Create(player.Username),
                Username = player.Username,
                Email = player.Email,
                IsAdmin = player.IsAdmin
            });
        }

        // POST api/auth/logout
        [HttpPost("logout")]
        public IActionResult Logout([FromHeader(Name = "Authorization")] string? authorization)
        {
            var token = BearerToken.Parse(authorization);
            if (token != null) _sessions.Remove(token);

            return NoContent();
        }
    }
}
