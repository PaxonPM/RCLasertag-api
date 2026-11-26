using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Models;

namespace RCLasertag_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TrucksController : ControllerBase
    {
        // GET api/trucks
        [HttpGet]
        public ActionResult<IEnumerable<string>> GetAll() => Ok(Player.AvailableTrucks);
    }
}
