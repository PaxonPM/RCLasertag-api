using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using RCLasertag_api.Services;

namespace RCLasertag_api.Security
{
    // Gør at [Authorize] virker med de tokens, SessionStore udsteder ved login.
    // I en controller er User.Identity.Name brugernavnet på den, der er logget ind.
    public class SessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Session";

        private readonly SessionStore _sessions;

        public SessionAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            SessionStore sessions) : base(options, logger, encoder)
        {
            _sessions = sessions;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var token = BearerToken.Parse(Request.Headers.Authorization);
            var username = token == null ? null : await _sessions.GetUsernameAsync(token);
            if (username == null) return AuthenticateResult.NoResult();

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, username)], SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return AuthenticateResult.Success(ticket);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            Response.ContentType = "text/plain; charset=utf-8";
            return Response.WriteAsync("Du skal være logget ind");
        }
    }
}
