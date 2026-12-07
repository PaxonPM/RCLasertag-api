using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
using RCLasertag_api.Models;

namespace test
{
    public class PlayersControllerTests
    {
        private const string Password = "hemmelig1";

        private static PlayersController CreateController() => new(new PlayersRepository());

        private static RegisterPlayerDto NewDto(string username, string email, string truck) =>
            new() { Username = username, Email = email, TruckName = truck, Password = Password };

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
            var result = CreateController().Register(NewDto("Magictouch", "magic@test.dk", "Iron Hammer"));

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("Magictouch", ((PlayerProfileDto)created.Value!).Username);
        }

        [Fact]
        public void Register_StoresHashedPassword_NotPlainText()
        {
            var repo = new PlayersRepository();
            new PlayersController(repo).Register(NewDto("Magictouch", "magic@test.dk", "Iron Hammer"));

            var player = repo.GetByUsername("Magictouch")!;
            Assert.False(string.IsNullOrEmpty(player.PasswordHash));
            Assert.NotEqual(Password, player.PasswordHash);
            Assert.True(repo.VerifyPassword("Magictouch", Password));
        }

        [Fact]
        public void Register_DuplicateUsername_ReturnsConflict()
        {
            var result = CreateController().Register(NewDto("Frederik", "ny@test.dk", "Inferno X"));
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_DuplicateEmail_ReturnsConflict()
        {
            var result = CreateController().Register(NewDto("nyspiller", "frederik@torquewars.dk", "Inferno X"));
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_UnknownTruck_ReturnsBadRequest()
        {
            var result = CreateController().Register(NewDto("nyspiller", "ny@test.dk", "Batmobile"));
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Theory]
        [InlineData("Register")]
        [InlineData("login")]
        public void Register_ReservedUsername_ReturnsBadRequest(string username)
        {
            var result = CreateController().Register(NewDto(username, "ny@test.dk", "Inferno X"));
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public void GetByUsername_Existing_IncludesAvatarInProfile()
        {
            var result = CreateController().GetByUsername("frederik");

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var dto = Assert.IsType<PlayerProfileDto>(ok.Value);
            Assert.Contains(dto.Avatar, Player.AvailableAvatars);
        }

        [Fact]
        public void Register_WithAvatar_StoresChosenAvatar()
        {
            var dto = NewDto("Magictouch", "magic@test.dk", "Iron Hammer");
            dto.Avatar = "skull";

            var result = CreateController().Register(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("skull", ((PlayerProfileDto)created.Value!).Avatar);
        }

        [Fact]
        public void Register_WithoutAvatar_GetsDefaultAvatar()
        {
            var result = CreateController().Register(NewDto("Magictouch", "magic@test.dk", "Iron Hammer"));

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Contains(((PlayerProfileDto)created.Value!).Avatar, Player.AvailableAvatars);
        }

        [Fact]
        public void Register_UnknownAvatar_ReturnsBadRequest()
        {
            var dto = NewDto("Magictouch", "magic@test.dk", "Iron Hammer");
            dto.Avatar = "uploaded-photo.png";

            var result = CreateController().Register(dto);

            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    }
}
