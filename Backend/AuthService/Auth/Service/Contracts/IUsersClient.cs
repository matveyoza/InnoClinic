using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IUsersClient
    {
        Task<bool> CreateUserProfileAsync(UserProfileCreationDto userDto, CancellationToken cancellationToken = default);
        Task<bool> DeleteUserProfileAsync(Guid userId);
    }
}
