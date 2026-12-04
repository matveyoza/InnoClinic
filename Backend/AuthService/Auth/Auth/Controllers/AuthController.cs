using Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

namespace Auth.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly UserManager<User> _userManager;

        public AuthController(IAuthService authService, UserManager<User> userManager)
        {
            _authService = authService;
            _userManager = userManager;
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterUserAsync([FromBody] UserForRegistrationDto registerDto)
        {
            var result = await _authService.RegisterUserAsync(registerDto);

            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, result.ErrorMessage);
            }

            return StatusCode(result.StatusCode);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserForAuthenticationDto userDto)
        {
            var authResult = await _authService.AuthenticateUserAsync(userDto);
            if (!authResult.IsSuccess)
                return StatusCode(authResult.StatusCode, authResult.ErrorMessage);

            var user = authResult.Value;

            var tokenResult = await _authService.CreateTokenAsync(user);
            if (!tokenResult.IsSuccess)
                return StatusCode(tokenResult.StatusCode, tokenResult.ErrorMessage);

            var tokenDto = tokenResult.Value;

            Response.Cookies.Append("AuthToken", tokenDto.AccessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/",
                Expires = DateTimeOffset.UtcNow.AddHours(24)
            });

            var roles = await _userManager.GetRolesAsync(user);
            var primaryRole = roles.FirstOrDefault();

            return StatusCode(tokenResult.StatusCode, new
            {
                id = user.Id,
                userName = user.UserName ?? user.Email,
                email = user.Email,
                role = primaryRole,
                token = tokenDto.AccessToken
            });
        }

        [HttpGet("logout")]
        [Authorize]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("AuthToken");
            return Ok();
        }
    }
}