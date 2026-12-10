using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Models;
using RCLasertag_api.Repositories;

namespace test
{
    public class AvatarsControllerTests
    {
        private readonly PlayersRepository _repo = new();
        private readonly AvatarsController _controller;

        public AvatarsControllerTests()
        {
            _controller = new AvatarsController(_repo);
        }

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
            var result = _controller.LoggedInAs("frederik").SetAvatar("frederik", Choose("bolt"));

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("bolt", Assert.IsType<PlayerProfileDto>(ok.Value).Avatar);
            Assert.Equal("bolt", _repo.GetByUsername("frederik")!.Avatar);
        }

        [Fact]
        public void SetAvatar_UsernameInOtherCase_StillChangesOwnAvatar()
        {
            var result = _controller.LoggedInAs("frederik").SetAvatar("FREDERIK", Choose("crown"));

            Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("crown", _repo.GetByUsername("frederik")!.Avatar);
        }

        [Fact]
        public void SetAvatar_OtherPlayersProfile_ReturnsForbiddenAndChangesNothing()
        {
            var before = _repo.GetByUsername("dustqueen")!.Avatar;

            var result = _controller.LoggedInAs("frederik").SetAvatar("dustqueen", Choose("skull"));

            var forbidden = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(403, forbidden.StatusCode);
            Assert.Equal(before, _repo.GetByUsername("dustqueen")!.Avatar);
        }

        [Fact]
        public void SetAvatar_UnknownAvatar_ReturnsBadRequestAndChangesNothing()
        {
            var before = _repo.GetByUsername("frederik")!.Avatar;

            var result = _controller.LoggedInAs("frederik").SetAvatar("frederik", Choose("uploaded-photo.png"));

            Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal(before, _repo.GetByUsername("frederik")!.Avatar);
        }
    }
}