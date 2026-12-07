using AutoMapper;
using Entities.Models;
using Entities.Shared.Entities.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

namespace Service;

public class UserService : IUserService
{
    private readonly UserManager<User> _userManager;
    private readonly IMapper _mapper;
    private readonly ILogger<UserService> _logger;

    public UserService(UserManager<User> userManager, IMapper mapper, ILogger<UserService> logger)
    {
        _userManager = userManager;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<UserDto>>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users.AsNoTracking().ToListAsync(cancellationToken);

        var dtos = _mapper.Map<IEnumerable<UserDto>>(users);
        return Result<IEnumerable<UserDto>>.Success(dtos, statusCode: StatusCodes.Status200OK);
    }

    public async Task<Result<UserDto>> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id.ToString(), cancellationToken);

        if (user is null)
            return Result<UserDto>.Failure($"User with ID '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);

        var userDto = _mapper.Map<UserDto>(user);
        return Result<UserDto>.Success(userDto, statusCode: StatusCodes.Status200OK);
    }

    public async Task<Result> CreateUserProfileAsync(UserProfileDto profileDto)
    {
        var user = _mapper.Map<User>(profileDto);

        var result = await _userManager.CreateAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            _logger.LogError("Failed profile creation for ID {UserId}. Errors: {Errors}", user.Id, errors);
            return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
        }

        if (!string.IsNullOrWhiteSpace(profileDto.Role))
        {
            var roleResult = await _userManager.AddToRoleAsync(user, profileDto.Role);
            if (!roleResult.Succeeded)
            {
                _logger.LogWarning("Profile created, but failed to add role {Role} in UserService.", profileDto.Role);
                await _userManager.DeleteAsync(user);
                return Result.Failure($"Failed to assign role '{profileDto.Role}' to user.", statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        return Result.Success(statusCode: StatusCodes.Status201Created);
    }

    public async Task<Result> DeleteUserAsync(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());

        if (user is null)
            return Result.Failure($"User with ID '{id}' was not found.", statusCode: StatusCodes.Status404NotFound);

        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
            _logger.LogError("Failed to delete user with ID {UserId}. Errors: {Errors}", id, errors);
            return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
        }

        return Result.Success(statusCode: StatusCodes.Status204NoContent);
    }
}