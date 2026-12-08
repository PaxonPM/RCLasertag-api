using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;

namespace RCLasertag_api.Controllers;

[ApiController]
[Route("api/matches/{matchId:int}/ready")]
public class ReadyController : ControllerBase
{
    private static readonly ConcurrentDictionary<int, int> Ready = new();
    [HttpGet]
    public IActionResult Get(int matchId)
    {
        var flags = Ready.GetValueOrDefault(matchId);
        return Ok(new { player1 = (flags & 1) != 0, player2 = (flags & 2) != 0 });
    }
    [HttpPost("{player:int}")]
    public IActionResult SetReady(int matchId, int player)
    {
        if (matchId <= 0 || player is not (1 or 2)) return BadRequest();
        Ready.AddOrUpdate(matchId, player, (_, flags) => flags | player);
        return Get(matchId);
    }
}
