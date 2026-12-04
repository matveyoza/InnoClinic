using AutoMapper;
using Entities.Models;
using Entities.Shared;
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
        private readonly IUsersClient _usersClient;
        private readonly IServicesClient _servicesClient;
        private readonly UserManager<User> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;
        private readonly IMapper _mapper;

        public AuthService(UserManager<User> userManager, IConfiguration configuration, ILogger<AuthService> logger, IMapper mapper, IUsersClient usersClient, IServicesClient servicesClient)
        {
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
            _mapper = mapper;
            _usersClient = usersClient;
            _servicesClient = servicesClient;
        }

        public async Task<Result> RegisterUserAsync(UserForRegistrationDto registerDto)
        {
            var user = _mapper.Map<User>(registerDto);
            var createResult = await _userManager.CreateAsync(user, registerDto.Password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                _logger.LogError("Failed registration attempt for {Email}. Errors: {Errors}", registerDto.Email, errors);
                return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
            }

            var assignedRole = string.IsNullOrWhiteSpace(registerDto.Role) ? "Patient" : registerDto.Role.Trim();

            var roleResult = await _userManager.AddToRoleAsync(user, assignedRole);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                _logger.LogError("Failed to add role {Role} to user {Email}. Errors: {Errors}", assignedRole, registerDto.Email, errors);
                return Result.Failure(errors, statusCode: StatusCodes.Status400BadRequest);
            }

            var isDoctor = string.Equals(assignedRole, "Doctor", StringComparison.OrdinalIgnoreCase);

            var userProfileDto = _mapper.Map<UserProfileCreationDto>(registerDto);
            userProfileDto.Id = user.Id;
            userProfileDto.Role = assignedRole;
            
            var userProfileCreated = await _usersClient.CreateUserProfileAsync(userProfileDto);

            DoctorProfileCreationDto? doctorProfileDto = null;
            var doctorProfileCreated = true;

            if (isDoctor)
            {
                doctorProfileDto = _mapper.Map<DoctorProfileCreationDto>(registerDto);
                doctorProfileDto.UserId = user.Id;
                doctorProfileCreated = await _servicesClient.CreateDoctorProfileAsync(doctorProfileDto);
            }

            if (!userProfileCreated || !doctorProfileCreated)
            {
                await RollbackRegistrationAsync(user, isDoctor, userProfileCreated, doctorProfileCreated, registerDto.Email);

                return Result.Failure($"Failed to create profile (UserProfile: {userProfileCreated}, DoctorProfile: {doctorProfileCreated}).", statusCode: StatusCodes.Status502BadGateway);
            }

            _logger.LogInformation("User successfully registered: {Email} with role {Role} (IsDoctor: {IsDoctor})", registerDto.Email, assignedRole, isDoctor);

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

        private async Task RollbackRegistrationAsync(User user, bool isDoctor, bool userProfileCreated, bool doctorProfileCreated, string email)
        {
            if (Guid.TryParse(user.Id, out var userGuid))
            {
                if (userProfileCreated)
                {
                    await _usersClient.DeleteUserProfileAsync(userGuid);
                }

                if (isDoctor && doctorProfileCreated)
                {
                    await _servicesClient.DeleteDoctorProfileAsync(userGuid);
                }
            }
            else
            {
                _logger.LogWarning("Could not parse User.Id '{UserId}' as Guid during rollback for {Email}", user.Id, email);
            }

            await _userManager.DeleteAsync(user);

            _logger.LogError("Profile creation failed for {Email} (IsDoctor: {IsDoctor}, UserProfile: {UserCreated}, DoctorProfile: {DoctorCreated}). Rolled back created instances for {Id}.",
                email, isDoctor, userProfileCreated, doctorProfileCreated, user.Id);
        }
    }
}