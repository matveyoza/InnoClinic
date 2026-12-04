using AutoMapper;
using InnoClinic.Shared.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

namespace UsersPresentation.Controllers
{
    [Route("api/users")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IMapper _mapper;

        public UsersController(IUserService userService, ILogger<UsersController> logger, IMapper mapper)
        {
            _userService = userService;
            _mapper = mapper;
        }

        [HttpGet("current", Name = "GetCurrentUser")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                return StatusCode(StatusCodes.Status401Unauthorized, "Invalid or missing user ID claim in token.");

            var userResult = await _userService.GetUserByIdAsync(userId, cancellationToken);

            if (!userResult.IsSuccess)
                return StatusCode(userResult.StatusCode, userResult.ErrorMessage);

            var currentUser = userResult.Value;
            currentUser.Role = User.FindAll("role").Select(c => c.Value).ToArray();

            return StatusCode(userResult.StatusCode, currentUser);
        }

        [HttpGet(Name = "GetUsers")]
        [Authorize(Roles = $"{AppRoles.Doctor},{AppRoles.Admin}")]
        public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
        {
            var usersResult = await _userService.GetUsersAsync(cancellationToken);

            if (!usersResult.IsSuccess)
                return StatusCode(usersResult.StatusCode, usersResult.ErrorMessage);

            return StatusCode(usersResult.StatusCode, usersResult.Value);
        }

        [HttpGet("{id:guid}", Name = "UserById")]
        [Authorize(Roles = $"{AppRoles.Doctor},{AppRoles.Admin}")]
        public async Task<IActionResult> GetUser(Guid id, CancellationToken cancellationToken)
        {
            var userResult = await _userService.GetUserByIdAsync(id, cancellationToken);

            if (!userResult.IsSuccess)
                return StatusCode(userResult.StatusCode, userResult.ErrorMessage);

            return StatusCode(userResult.StatusCode, userResult.Value);
        }

        [AllowAnonymous]
        [HttpPost("profile")]
        public async Task<IActionResult> CreateUserProfile([FromBody] UserProfileDto profileDto)
        {
            var result = await _userService.CreateUserProfileAsync(profileDto);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode);
        }

        [HttpDelete("profile/{id:guid}")]
        [Authorize(Roles = $"{AppRoles.Admin}")]
        public async Task<IActionResult> DeleteUserAsync(Guid id)
        {
            var result = await _userService.DeleteUserAsync(id);

            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result.ErrorMessage);

            return StatusCode(result.StatusCode);
        }
    }
}