using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace test
{
    public class AvatarsControllerTests
    {
        private readonly PlayersRepository _repo = new();
        private readonly SessionStore _sessions = new();
        private readonly AvatarsController _controller;

        public AvatarsControllerTests()
        {
            _controller = new AvatarsController(_repo, _sessions);
        }

        // Logger spilleren ind og returnerer en Authorization-header
        private string LoggedInAs(string username) => "Bearer " + _sessions.Create(username);

        private static SetAvatarDto Choose(string avatar) => new() { Avatar = avatar };

        [Fact]
        public void GetAll_ReturnsExactlyEightDistinctAvatars()
        {
            var result = _controller.GetAll();

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var avatars = Assert.IsAssignableFrom<IEnumerable<string>>(ok.Value).ToList();
            Assert.Equal(8, avatars.Count);
            Assert.Equal(8, avatars.Distinct().Count());
        }

        [Fact]
        public void GetAll_ReturnsTheAvatarsFromThePlayerModel()
        {
            var result = _controller.GetAll();

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(Player.AvailableAvatars, ok.Value);
        }

        [Fact]
        public void SetAvatar_OwnProfile_ChangesAvatarAndReturnsProfile()
        {
            var result = _controller.SetAvatar("frederik", Choose("bolt"), LoggedInAs("frederik"));

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("bolt", Assert.IsType<PlayerProfileDto>(ok.Value).Avatar);
            Assert.Equal("bolt", _repo.GetByUsername("frederik")!.Avatar);
        }

        [Fact]
        public void SetAvatar_UsernameInOtherCase_StillChangesOwnAvatar()
        {
            var result = _controller.SetAvatar("FREDERIK", Choose("crown"), LoggedInAs("frederik"));

            Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("crown", _repo.GetByUsername("frederik")!.Avatar);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("Bearer ukendt-token")]
        [InlineData("Basic abc")]
        public void SetAvatar_NotLoggedIn_ReturnsUnauthorized(string? authorization)
        {
            var before = _repo.GetByUsername("frederik")!.Avatar;

            var result = _controller.SetAvatar("frederik", Choose("bolt"), authorization);

            Assert.IsType<UnauthorizedObjectResult>(result.Result);
            Assert.Equal(before, _repo.GetByUsername("frederik")!.Avatar);
        }

        [Fact]
        public void SetAvatar_OtherPlayersProfile_ReturnsForbiddenAndChangesNothing()
        {
            var before = _repo.GetByUsername("dustqueen")!.Avatar;

            var result = _controller.SetAvatar("dustqueen", Choose("skull"), LoggedInAs("frederik"));

            var forbidden = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(403, forbidden.StatusCode);
            Assert.Equal(before, _repo.GetByUsername("dustqueen")!.Avatar);
        }

        [Fact]
        public void SetAvatar_UnknownAvatar_ReturnsBadRequestAndChangesNothing()
        {
            var before = _repo.GetByUsername("frederik")!.Avatar;

            var result = _controller.SetAvatar("frederik", Choose("uploaded-photo.png"), LoggedInAs("frederik"));

            Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal(before, _repo.GetByUsername("frederik")!.Avatar);
        }
    }
}
