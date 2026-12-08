using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Security;

namespace test
{
    public class PlayersControllerTests
    {
        private const string Pw = PlayersRepository.SeedPassword;

        private static PlayersController CreateController() => new(new PlayersRepository(), new MatchesRepository());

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
            var dto = new RegisterPlayerDto { Username = "Magictouch", Email = "magic@test.dk", Password = "hemmelig1", TruckName = "Iron Hammer" };

            var result = CreateController().Register(dto);

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("Magictouch", ((PlayerProfileDto)created.Value!).Username);
        }

        [Fact]
        public void Register_DuplicateUsername_ReturnsConflict()
        {
            var dto = new RegisterPlayerDto { Username = "Frederik", Email = "ny@test.dk", Password = "hemmelig1", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_DuplicateEmail_ReturnsConflict()
        {
            var dto = new RegisterPlayerDto { Username = "nyspiller", Email = "frederik@torquewars.dk", Password = "hemmelig1", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<ConflictObjectResult>(result.Result);
        }

        [Fact]
        public void Register_UnknownTruck_ReturnsBadRequest()
        {
            var dto = new RegisterPlayerDto { Username = "nyspiller", Email = "ny@test.dk", Password = "hemmelig1", TruckName = "Batmobile" };
            var result = CreateController().Register(dto);
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }
    
        [Fact]
        public void Register_ReservedUsername_ReturnsBadRequest()
        {
            var dto = new RegisterPlayerDto { Username = "Register", Email = "ny@test.dk", Password = "hemmelig1", TruckName = "Inferno X" };
            var result = CreateController().Register(dto);
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public void Register_StoresHashedPassword()
        {
            var repo = new PlayersRepository();
            var controller = new PlayersController(repo, new MatchesRepository());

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
            var controller = new PlayersController(repo, new MatchesRepository());

            var result = controller.ChangeUsername("frederik", new ChangeUsernameDto { NewUsername = "Fred_99", CurrentPassword = Pw });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("Fred_99", ((PlayerProfileDto)ok.Value!).Username);
            Assert.Null(repo.GetByUsername("frederik"));
            Assert.NotNull(repo.GetByUsername("fred_99"));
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
            var controller = new PlayersController(new PlayersRepository(), matches);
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
            var controller = new PlayersController(repo, new MatchesRepository());

            var result = controller.ChangePassword("frederik", new ChangePasswordDto { CurrentPassword = Pw, NewPassword = "nytpassword" });

            Assert.IsType<NoContentResult>(result);
            var hash = repo.GetByUsername("frederik")!.PasswordHash;
            Assert.True(PasswordHelper.Verify(hash, "nytpassword"));
            Assert.False(PasswordHelper.Verify(hash, Pw));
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
