using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MatchesController : ControllerBase
    {
        private readonly IMatchesRepository _matches;
        private readonly IPlayersRepository _players;

        public MatchesController(IMatchesRepository matches, IPlayersRepository players)
        {
            _matches = matches;
            _players = players;
        }

        // POST api/matches
        // Body: { "inviterUsername": "frederik", "opponentUsername": "dustqueen" }
        [HttpPost]
        public async Task<ActionResult<MatchDto>> Create([FromBody] CreateMatchDto dto)
        {
            var inviter = await _players.GetByUsernameAsync(dto.InviterUsername.Trim());
            if (inviter == null)
                return NotFound($"Spilleren \"{dto.InviterUsername.Trim()}\" findes ikke");

            var opponent = await _players.GetByUsernameAsync(dto.OpponentUsername.Trim());
            if (opponent == null)
                return NotFound($"Spilleren \"{dto.OpponentUsername.Trim()}\" findes ikke");

            if (inviter.Id == opponent.Id)
                return BadRequest("Du kan ikke spille mod dig selv");

            var match = new Match { Player1 = inviter, Player2 = opponent };
            await _matches.AddAsync(match);

            return CreatedAtAction(nameof(GetById), new { id = match.Id }, MatchDto.FromMatch(match));
        }

        // GET api/matches/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MatchDto>> GetById(int id)
        {
            var match = await _matches.GetByIdAsync(id);
            if (match == null) return NotFound();

            return Ok(MatchDto.FromMatch(match));
        }

        // GET api/matches/active
        [HttpGet("active")]
        public async Task<ActionResult<MatchDto>> GetActive()
        {
            var match = await _matches.GetActiveAsync();
            if (match == null) return NotFound();

            return Ok(MatchDto.FromMatch(match));
        }

        // POST api/matches/active/state
        // Kaldes af Pi 1
        [HttpPost("active/state")]
        public async Task<ActionResult<MatchDto>> ReportState([FromBody] GameStateDto dto)
        {
            var match = await _matches.UpdateActiveAsync(
                m => m.ApplyGameState(dto.Round, dto.Phase, dto.Hp1, dto.Hp2, dto.Winner, dto.MaxHp));

            if (match == null) return NotFound("Der er ingen aktiv kamp");

            return Ok(MatchDto.FromMatch(match));
        }
    }
}
