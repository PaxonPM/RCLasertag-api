using Microsoft.AspNetCore.Mvc;
using RCLasertag_api.Controllers;
using RCLasertag_api.DTOs;
using RCLasertag_api.Repositories;
using RCLasertag_api.Services;

namespace test
{
    public class AuthControllerTests
    {
        private readonly SessionStore _sessions = new(TimeProvider.System);
        private readonly AuthController _controller;

        public AuthControllerTests()
        {
            _controller = new AuthController(new PlayersRepository(), _sessions);
        }

        private static LoginDto Credentials(string username, string password) =>
            new() { Username = username, Password = password };

        private LoginResponseDto LoginAsFrederik()
        {
            var result = _controller.Login(Credentials("frederik", PlayersRepository.SeedPassword));
            var ok = Assert.IsType<OkObjectResult>(result.Result);
            return Assert.IsType<LoginResponseDto>(ok.Value);
        }

        [Fact]
        public void Login_ValidCredentials_ReturnsOkWithToken()
        {
            var response = LoginAsFrederik();

            Assert.False(string.IsNullOrWhiteSpace(response.Token));
            Assert.Equal("frederik", response.Username);
            Assert.Equal("frederik@torquewars.dk", response.Email);
        }

        [Fact]
        public void Login_RegularPlayer_IsNotAdmin()
        {
            Assert.False(LoginAsFrederik().IsAdmin);
        }

        [Fact]
        public void Login_Administrator_ReturnsIsAdmin()
        {
            var result = _controller.Login(Credentials("RubberDuck", PlayersRepository.SeedPassword));

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.True(((LoginResponseDto)ok.Value!).IsAdmin);
        }

        [Fact]
        public void Login_UsernameInOtherCase_ReturnsStoredUsername()
        {
            var result = _controller.Login(Credentials("FREDERIK", PlayersRepository.SeedPassword));

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal("frederik", ((LoginResponseDto)ok.Value!).Username);
        }

        [Fact]
        public void Login_WrongPassword_ReturnsUnauthorized()
        {
            var result = _controller.Login(Credentials("frederik", "forkert"));

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result.Result);
            Assert.Equal(AuthController.WrongCredentialsMessage, unauthorized.Value);
        }

        [Fact]
        public void Login_UnknownUser_ReturnsUnauthorized()
        {
            var result = _controller.Login(Credentials("findesikke", PlayersRepository.SeedPassword));

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result.Result);
            Assert.Equal(AuthController.WrongCredentialsMessage, unauthorized.Value);
        }

        [Fact]
        public void Login_ThenSessionStoreKnowsToken()
        {
            var response = LoginAsFrederik();

            Assert.Equal("frederik", _sessions.GetUsername(response.Token));
        }

        [Fact]
        public void Logout_ValidToken_ReturnsNoContentAndRemovesSession()
        {
            var response = LoginAsFrederik();

            var result = _controller.Logout("Bearer " + response.Token);

            Assert.IsType<NoContentResult>(result);
            Assert.Null(_sessions.GetUsername(response.Token));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Bearer ukendt-token")]
        [InlineData("ikke-en-bearer-header")]
        public void Logout_MissingOrUnknownToken_ReturnsNoContent(string? authorization)
        {
            var result = _controller.Logout(authorization);
            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public void Logout_OnlyRemovesOwnSession()
        {
            var first = LoginAsFrederik();
            var second = LoginAsFrederik();

            _controller.Logout("Bearer " + first.Token);

            Assert.Null(_sessions.GetUsername(first.Token));
            Assert.Equal("frederik", _sessions.GetUsername(second.Token));
        }
    }
}
