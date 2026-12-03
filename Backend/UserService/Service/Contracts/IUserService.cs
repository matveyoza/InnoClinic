using Entities.Shared;
using Entities.Shared.Entities.Shared;
using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IUserService
    {
        Task<Result<IEnumerable<UserDto>>> GetUsersAsync(CancellationToken cancellationToken = default);
        Task<Result<UserDto>> GetUserByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<Result> CreateUserProfileAsync(UserProfileDto profileDto);
        Task<Result> DeleteUserAsync(Guid id);
    }
}
