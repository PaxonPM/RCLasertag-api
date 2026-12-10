using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace test
{
    public static class LoginExtensions
    {
        // Kalder controlleren som en spiller, der er logget ind.
        // At [Authorize] afviser kald uden login, testes i ApiContractTests.
        public static T LoggedInAs<T>(this T controller, string username) where T : ControllerBase
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, username)], "Test");
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
            return controller;
        }
    }
}
