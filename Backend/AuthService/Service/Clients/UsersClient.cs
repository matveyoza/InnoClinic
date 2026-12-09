using Microsoft.Extensions.Logging;
using Service.Constants;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using System.Net.Http.Json;

public sealed class UsersClient(HttpClient httpClient, ILogger<UsersClient> logger) : IUsersClient
{
    public async Task<bool> CreateUserProfileAsync(UserProfileCreationDto userDto, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync($"{AppConstants.ApiRoute}/users/profile", userDto, cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to UserService when creating profile for {UserId}", userDto.Id);
            return false;
        }
    }

    public async Task<bool> DeleteUserProfileAsync(Guid userId)
    {
        try
        {
            var response = await httpClient.DeleteAsync($"{AppConstants.ApiRoute}/users/profile/{userId}");

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Rollback failed: could not delete UserProfile for {UserId}. Status: {StatusCode}", userId, response.StatusCode);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to UserService during rollback deletion for {UserId}", userId);
            return false;
        }
    }
}