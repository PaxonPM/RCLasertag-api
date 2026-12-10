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

        [EndpointSummary("Opret en kamp")]
        [EndpointDescription("Den, der inviterer, er spiller 1 (Pi 1, venstre side). Modstanderen er spiller 2 (Pi 2, højre side). Der kan kun være én aktiv kamp, så en ny kamp annullerer den gamle.")]
        [ProducesResponseType<MatchDto>(201, Description = "Kampen er oprettet")]
        [ProducesResponseType<string>(400, Description = "Et brugernavn mangler, eller man spiller mod sig selv")]
        [ProducesResponseType<string>(404, Description = "En af spillerne findes ikke")]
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

        [EndpointSummary("Hent en kamp")]
        [EndpointDescription("Status er Waiting, Countdown, Playing, Finished eller Cancelled. En slettet spiller vises som Slettet spiller.")]
        [ProducesResponseType<MatchDto>(200, Description = "Kampen")]
        [ProducesResponseType(404, Description = "Kampen findes ikke")]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MatchDto>> GetById(int id)
        {
            var match = await _matches.GetByIdAsync(id);
            if (match == null) return NotFound();

            return Ok(MatchDto.FromMatch(match));
        }

        [EndpointSummary("Hent den aktive kamp")]
        [EndpointDescription("Bruges af Pi 1 til at finde den kamp, der skal rapporteres til.")]
        [ProducesResponseType<MatchDto>(200, Description = "Den aktive kamp")]
        [ProducesResponseType(404, Description = "Der er ingen aktiv kamp")]
        [HttpGet("active")]
        public async Task<ActionResult<MatchDto>> GetActive()
        {
            var match = await _matches.GetActiveAsync();
            if (match == null) return NotFound();

            return Ok(MatchDto.FromMatch(match));
        }

        [EndpointSummary("Rapportér kampens tilstand")]
        [EndpointDescription("Kaldes af Pi 1. Phase er COUNTDOWN, PLAYING eller RESULT, og kampen starter ved første COUNTDOWN. Winner er 1, 2 eller null. Ved RESULT med en vinder opdateres begge spilleres statistik én gang.")]
        [ProducesResponseType<MatchDto>(200, Description = "Kampen efter opdateringen")]
        [ProducesResponseType<string>(404, Description = "Der er ingen aktiv kamp")]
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
