using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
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
            // Samme besked uanset om brugernavn eller password er forkert,
            // så man ikke kan bruge login til at finde ud af hvilke brugere der findes
            if (!_repo.VerifyPassword(dto.Username, dto.Password))
                return Unauthorized(WrongCredentialsMessage);

            var player = _repo.GetByUsername(dto.Username)!;

            return Ok(new LoginResponseDto
            {
                Token = _sessions.Create(player.Username),
                Username = player.Username,
                Email = player.Email
            });
        }

        // POST api/auth/logout  (header: Authorization: Bearer <token>)
        // Svarer altid 204, så log ud aldrig fejler for brugeren
        [HttpPost("logout")]
        public IActionResult Logout([FromHeader(Name = "Authorization")] string? authorization)
        {
            const string prefix = "Bearer ";
            if (authorization != null && authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                _sessions.Remove(authorization[prefix.Length..].Trim());

            return NoContent();
        }
    }
}
