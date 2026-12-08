using Entities.Models;
using Entities.Shared;
using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IAuthService
    {
        Task<Result> RegisterUserAsync(UserForRegistrationDto registerDto);
        Task<Result<User>> AuthenticateUserAsync(UserForAuthenticationDto userForAuth);
        Task<Result<TokenDto>> CreateTokenAsync(User user);
    }
}
