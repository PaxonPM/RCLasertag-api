using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlayersController : ControllerBase
    {
        private readonly IPlayersRepository _repo;

        public PlayersController(IPlayersRepository repo)
        {
            _repo = repo;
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
    }
}
