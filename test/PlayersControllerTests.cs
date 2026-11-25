using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;

namespace test
{
    public class PlayersControllerTests
    {
        private static PlayersController CreateController() => new(new PlayersRepository());

        [Fact]
        public void GetByUsername_Existing_ReturnsOk()
        {
            var result = CreateController().GetByUsername("frederik");

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var dto = Assert.IsType<PlayerProfileDto>(ok.Value);
            Assert.Equal("frederik", dto.Username);
        }

        [Fact]
        public void GetByUsername_Unknown_ReturnsNotFound()
        {
            var result = CreateController().GetByUsername("findesikke");
            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public void Register_Valid_ReturnsCreated()
        {
            var dto = new RegisterPlayerDto { Username = "Magictouch", Email = "magic@test.dk", TruckName = "Iron Hammer" };

            var result = CreateController().Register(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("Magictouch", ((PlayerProfileDto)created.Value!).Username);
        }

        [Fact]
        public void Register_DuplicateUsername_ReturnsConflict()
        {
            var dto = new RegisterPlayerDto { Username = "Frederik", Email = "ny@test.dk", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_DuplicateEmail_ReturnsConflict()
        {
            var dto = new RegisterPlayerDto { Username = "nyspiller", Email = "frederik@torquewars.dk", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_UnknownTruck_ReturnsBadRequest()
        {
            var dto = new RegisterPlayerDto { Username = "nyspiller", Email = "ny@test.dk", TruckName = "Batmobile" };
            var result = CreateController().Register(dto);
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    
        [Fact]
        public void Register_ReservedUsername_ReturnsBadRequest()
        {
            var dto = new RegisterPlayerDto { Username = "Register", Email = "ny@test.dk", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    }
}
