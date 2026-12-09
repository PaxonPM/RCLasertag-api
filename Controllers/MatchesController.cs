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
        public ActionResult<MatchDto> Create([FromBody] CreateMatchDto dto)
        {
            var inviter = _players.GetByUsername(dto.InviterUsername.Trim());
            if (inviter == null)
                return NotFound($"Spilleren \"{dto.InviterUsername.Trim()}\" findes ikke");

            var opponent = _players.GetByUsername(dto.OpponentUsername.Trim());
            if (opponent == null)
                return NotFound($"Spilleren \"{dto.OpponentUsername.Trim()}\" findes ikke");

            if (inviter.Id == opponent.Id)
                return BadRequest("Du kan ikke spille mod dig selv");

            // Brug brugernavnene som de står i mock-dataen (rigtig stavemåde)
            var match = _matches.Add(new Match
            {
                Player1Username = inviter.Username,
                Player2Username = opponent.Username
            });

            return CreatedAtAction(nameof(GetById), new { id = match.Id }, ToDto(match));
        }

        // GET api/matches/5
        [HttpGet("{id:int}")]
        public ActionResult<MatchDto> GetById(int id)
        {
            var match = _matches.GetById(id);
            if (match == null) return NotFound();

            return Ok(ToDto(match));
        }

        // GET api/matches/active
        [HttpGet("active")]
        public ActionResult<MatchDto> GetActive()
        {
            var match = _matches.GetActive();
            if (match == null) return NotFound();

            return Ok(ToDto(match));
        }

        // POST api/matches/active/state
        // Kaldes af Pi 1, hver gang HP eller fase ændrer sig.
        [HttpPost("active/state")]
        public ActionResult<MatchDto> ReportState([FromBody] GameStateDto dto)
        {
            var match = _matches.UpdateActive(
                m => m.ApplyGameState(dto.Round, dto.Phase, dto.Hp1, dto.Hp2, dto.Winner, dto.MaxHp),
                out var changed);

            if (match == null) return NotFound("Der er ingen aktiv kamp");

            // Kampen er ikke aktiv mere når den er færdig, så den bliver kun
            // fundet (og talt med i statistikken) én gang - også hvis Pi'en
            // sender RESULT igen.
            if (changed && match.Status == MatchStatus.Finished)
                RecordStats(match);

            return Ok(ToDto(match));
        }

        // Uden en vinder (fx afbrudt kamp) tæller kampen ikke med i statistikken.
        private void RecordStats(Match match)
        {
            if (match.WinnerSlot is not (1 or 2)) return;

            _players.RecordMatchResult(match.Player1Username, match.WinnerSlot == 1, match.Player1Hits);
            _players.RecordMatchResult(match.Player2Username, match.WinnerSlot == 2, match.Player2Hits);
        }

        private MatchDto ToDto(Match match) =>
            MatchDto.FromMatch(match, username => _players.GetByUsername(username)?.TruckName ?? "");
    }
}
