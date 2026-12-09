using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;
using RCLasertag_api.Services;

namespace test
{
    public class PlayersControllerTests
    {
        private const string Pw = PlayersRepository.SeedPassword;
        private const string Password = "hemmelig1";

        private static PlayersController CreateController() => new(new PlayersRepository(), new MatchesRepository(), new SessionStore());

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
            new PlayersController(repo, new MatchesRepository(), new SessionStore()).Register(NewDto("Magictouch", "magic@test.dk", "Iron Hammer"));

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

        [Fact]
        public void Register_StoresHashedPassword()
        {
            var repo = new PlayersRepository();
            var controller = new PlayersController(repo, new MatchesRepository(), new SessionStore());

            controller.Register(new RegisterPlayerDto { Username = "Magictouch", Email = "magic@test.dk", Password = "hemmelig1", TruckName = "Iron Hammer" });

            var hash = repo.GetByUsername("Magictouch")!.PasswordHash;
            Assert.NotEqual("hemmelig1", hash);
            Assert.True(PasswordHelper.Verify(hash, "hemmelig1"));
        }

        // ---------- Skift brugernavn ----------

        [Fact]
        public void ChangeUsername_Valid_ReturnsOkAndRenames()
        {
            var repo = new PlayersRepository();
            var controller = new PlayersController(repo, new MatchesRepository(), new SessionStore());

            var result = controller.ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = Pw });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("Fred_99", ((PlayerProfileDto)ok.Value!).Username);
            Assert.Null(repo.GetByUsername("frederik"));
            Assert.NotNull(repo.GetByUsername("fred_99"));
        }

        [Fact]
        public void ChangeUsername_Valid_KeepsLoginSessionOnNewName()
        {
            var sessions = new SessionStore();
            var controller = new PlayersController(new PlayersRepository(), new MatchesRepository(), sessions);
            var token = sessions.Create("frederik");

            controller.ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = Pw });

            Assert.Equal("Fred_99", sessions.GetUsername(token));
        }

        [Fact]
        public void ChangeUsername_OnlyCaseChange_IsAllowed()
        {
            var result = CreateController().ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Frederik", CurrentPassword = Pw });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("Frederik", ((PlayerProfileDto)ok.Value!).Username);
        }

        [Fact]
        public void ChangeUsername_WrongPassword_ReturnsUnauthorized()
        {
            var result = CreateController().ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = "forkert" });
            Assert.IsType<UnauthorizedObjectResult>(result.Result);
        }

        [Fact]
        public void ChangeUsername_Taken_ReturnsConflict()
        {
            var result = CreateController().ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "DustQueen", CurrentPassword = Pw });
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void ChangeUsername_Reserved_ReturnsBadRequest()
        {
            var result = CreateController().ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "register", CurrentPassword = Pw });
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public void ChangeUsername_UnknownPlayer_ReturnsNotFound()
        {
            var result = CreateController().ChangeUsername("findesikke", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = Pw });
            Assert.IsType<NotFoundResult>(result.Result);
        }

        [Fact]
        public void ChangeUsername_UpdatesExistingMatches()
        {
            var matches = new MatchesRepository();
            var controller = new PlayersController(new PlayersRepository(), matches, new SessionStore());
            var match = matches.Add(new Match { Player1Username = "frederik", Player2Username = "dustqueen" });

            controller.ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = Pw });

            Assert.Equal("Fred_99", matches.GetById(match.Id)!.Player1Username);
            Assert.Equal("dustqueen", matches.GetById(match.Id)!.Player2Username);
        }

        // ---------- Skift password ----------

        [Fact]
        public void ChangePassword_Valid_ReturnsNoContentAndNewPasswordWorks()
        {
            var repo = new PlayersRepository();
            var controller = new PlayersController(repo, new MatchesRepository(), new SessionStore());

            var result = controller.ChangePassword("frederik", new ChangePasswordDto { CurrentPassword = Pw, NewPassword = "nytpassword" });

            Assert.IsType<NoContentResult>(result);
            var hash = repo.GetByUsername("frederik")!.PasswordHash;
            Assert.True(PasswordHelper.Verify(hash, "nytpassword"));
            Assert.False(PasswordHelper.Verify(hash, Pw));
        }

        [Fact]
        public void RegisteredPlayer_CanChangeUsernameAndPasswordAndLogIn()
        {
            var repo = new PlayersRepository();
            var players = new PlayersController(repo, new MatchesRepository(), new SessionStore());
            var auth = new AuthController(repo, new SessionStore());

            Assert.IsType<CreatedAtActionResult>(players.Register(NewDto("Magictouch", "magic@test.dk", "Iron Hammer")).Result);
            Assert.IsType<OkObjectResult>(auth.Login(new LoginDto { Username = "Magictouch", Password = Password }).Result);
            Assert.IsType<OkObjectResult>(players.ChangeUsername("Magictouch", new ChangeUsernameDto { NewUsername = "Magic_2", CurrentPassword = Password }).Result);
            Assert.IsType<NoContentResult>(players.ChangePassword("Magic_2", new ChangePasswordDto { CurrentPassword = Password, NewPassword = "nytpassword" }));
            Assert.IsType<UnauthorizedObjectResult>(auth.Login(new LoginDto { Username = "Magic_2", Password = Password }).Result);
            Assert.IsType<OkObjectResult>(auth.Login(new LoginDto { Username = "Magic_2", Password = "nytpassword" }).Result);
        }

        [Fact]
        public void ChangePassword_WrongCurrentPassword_ReturnsUnauthorized()
        {
            var result = CreateController().ChangePassword("frederik", new ChangePasswordDto { CurrentPassword = "forkert", NewPassword = "nytpassword" });
            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        [Fact]
        public void ChangePassword_SameAsCurrent_ReturnsBadRequest()
        {
            var result = CreateController().ChangePassword("frederik", new ChangePasswordDto { CurrentPassword = Pw, NewPassword = Pw });
            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public void ChangePassword_UnknownPlayer_ReturnsNotFound()
        {
            var result = CreateController().ChangePassword("findesikke", new ChangePasswordDto { CurrentPassword = Pw, NewPassword = "nytpassword" });
            Assert.IsType<NotFoundResult>(result);
        }
    }
}
