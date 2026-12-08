using Microsoft.Extensions.Logging;
using Service.Constants;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using System.Net.Http.Json;

public sealed class ServicesClient(HttpClient httpClient, ILogger<ServicesClient> logger) : IServicesClient
{
    public async Task<bool> CreateDoctorProfileAsync(DoctorProfileCreationDto doctorDto, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync($"{AppConstants.ApiRoute}/services/doctor-profiles", doctorDto, cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to ServicesService when creating profile for {UserId}", doctorDto.UserId);
            return false;
        }
    }

    public async Task<bool> DeleteDoctorProfileAsync(Guid userId)
    {
        try
        {
            var response = await httpClient.DeleteAsync($"{AppConstants.ApiRoute}/services/doctor-profiles/{userId}");

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Rollback failed: could not delete DoctorProfile for {UserId}. Status: {StatusCode}", userId, response.StatusCode);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to connect to ServicesService during rollback deletion for {UserId}", userId);
            return false;
        }
    }
}