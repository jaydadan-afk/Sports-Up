using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsUp.DTOs;
using SportsUp.Services.Interfaces;

namespace SportsUp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(IAuthService auth) : ControllerBase
    {
        /// <summary>Sign in with email and password. Returns a JWT to use as "Bearer {token}".</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponseDTO>> Login(LoginRequestDTO request)
        {
            var result = await auth.LoginAsync(request);
            return result is null
                ? Unauthorized(new { message = "Invalid email or password." })
                : Ok(result);
        }

        /// <summary>Shows who the current token belongs to.</summary>
        [HttpGet("me")]
        [Authorize]
        public IActionResult Me() => Ok(User.Claims.ToDictionary(c => c.Type, c => c.Value));
    }
}
