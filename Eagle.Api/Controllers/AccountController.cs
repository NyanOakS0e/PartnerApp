using Eagle.Api.ServiceInterfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Eagle.Api.Models;

namespace Eagle.Api.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {

        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        #region LogIn

        [HttpPost]
        [Route("login")]
     
        public IActionResult Login([FromBody] LoginRequest request)
        {

            if (request.Username == "admin" && request.Password == "password")
            {
                var accessToken = _authService.CreateAccessToken("1", request.Username, new List<string> { "Admin" });
                Console.WriteLine("Login request handled by {Instance}"+ Environment.MachineName);

                return Ok(new { AccessToken = accessToken });
            }



            return Unauthorized();
        }
        #endregion
    }
}
