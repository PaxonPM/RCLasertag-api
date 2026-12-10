using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Models;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TrucksController : ControllerBase
    {
        [EndpointSummary("Hent de trucks, man kan vælge")]
        [ProducesResponseType<IEnumerable<string>>(200, Description = "Liste med truckenes navne")]
        [HttpGet]
        public ActionResult<IEnumerable<string>> GetAll() => Ok(Player.AvailableTrucks);
    }
}
