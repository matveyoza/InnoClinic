using AutoMapper;
using Entities.Models;
using Entities.Shared;
using InnoClinic.Shared.Events;
using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Service
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;
        private readonly IMapper _mapper;
        private readonly IPublishEndpoint _publishEndpoint;

        public AuthService(UserManager<User> userManager, IConfiguration configuration, ILogger<AuthService> logger, IMapper mapper, IPublishEndpoint publishEndpoint)
        {
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
            _mapper = mapper;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<Result> RegisterUserAsync(UserForRegistrationDto registerDto)
        {
            var assignedRole = string.IsNullOrWhiteSpace(registerDto.Role) ? "Patient" : registerDto.Role.Trim();
            var isDoctor = string.Equals(assignedRole, "Doctor", StringComparison.OrdinalIgnoreCase);

            if (isDoctor && (registerDto.AppointmentDuration is null || registerDto.AppointmentDuration <= 0))
                return Result.Failure("Appointment duration must be greater than zero for doctors.", statusCode: StatusCodes.Status400BadRequest);

            var user = _mapper.Map<User>(registerDto);
            var createResult = await _userManager.CreateAsync(user, registerDto.Password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                _logger.LogError("Failed registration attempt for {Email}. Errors: {Errors}", registerDto.Email, errors);
                return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, assignedRole);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                _logger.LogError("Failed to add role {Role} to user {Email}. Errors: {Errors}", assignedRole, registerDto.Email, errors);
                return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
            }

            await _publishEndpoint.Publish(new UserRegisteredEvent
            {
                UserId = user.Id,
                Email = registerDto.Email ?? string.Empty,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName,
                UserName = registerDto.UserName,
                Role = assignedRole,
                Specialty = isDoctor ? registerDto.Specialty : null,
                RoomNumber = isDoctor ? registerDto.RoomNumber : null,
                AppointmentDuration = isDoctor ? registerDto.AppointmentDuration : null
            });

            _logger.LogInformation("User successfully registered and UserRegisteredEvent published: {Email} with role {Role} (IsDoctor: {IsDoctor})", registerDto.Email, assignedRole, isDoctor);

            return Result.Success(statusCode: StatusCodes.Status201Created);
        }

        public async Task<Result<User>> AuthenticateUserAsync(UserForAuthenticationDto userForAuth)
        {
            var user = await _userManager.FindByEmailAsync(userForAuth.Email);

            if (user == null || !await _userManager.CheckPasswordAsync(user, userForAuth.Password))
            {
                return Result<User>.Failure("Invalid credentials.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Result<User>.Success(user, statusCode: StatusCodes.Status200OK);
        }

        public async Task<Result<TokenDto>> CreateTokenAsync(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
            var validIssuer = Environment.GetEnvironmentVariable("JWT_VALID_ISSUER");
            var validAudience = Environment.GetEnvironmentVariable("JWT_VALID_AUDIENCE");

            if (string.IsNullOrWhiteSpace(secretKey))
            {
                _logger.LogError("JWT_SECRET_KEY is missing or empty.");
                return Result<TokenDto>.Failure("JWT secret key is not configured.", statusCode: StatusCodes.Status500InternalServerError);
            }

            var roles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new("sub", user.Id)
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim("role", role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenOptions = new JwtSecurityToken(
                issuer: validIssuer,
                audience: validAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(jwtSettings["expiresInMinutes"] ?? "1440")),
                signingCredentials: credentials
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(tokenOptions);

            return Result<TokenDto>.Success(new TokenDto { AccessToken = accessToken }, statusCode: StatusCodes.Status200OK);
        }
    }
}