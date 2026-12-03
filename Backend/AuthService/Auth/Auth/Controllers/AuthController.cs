using Entities.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

namespace Auth.Controllers;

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

        if (result.IsFailure)
        {
            return BadRequest(new { code = result.Error.Code, error = result.Error.Message });
        }

        return Created();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] UserForAuthenticationDto userDto)
    {
        var authResult = await _authService.AuthenticateUserAsync(userDto);
        if (authResult.IsFailure)
        {
            return Unauthorized(new { code = authResult.Error.Code, message = authResult.Error.Message });
        }

        var user = authResult.Value;

        var tokenResult = await _authService.CreateTokenAsync(user);
        if (tokenResult.IsFailure || string.IsNullOrEmpty(tokenResult.Value.AccessToken))
        {
            var code = tokenResult.IsFailure ? tokenResult.Error.Code : "Auth.TokenGenerationFailed";
            var message = tokenResult.IsFailure ? tokenResult.Error.Message : "Token generation failed";
            return BadRequest(new { code, message });
        }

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
        var primaryRole = roles.FirstOrDefault() ?? "Patient";

        return Ok(new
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