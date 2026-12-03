using Microsoft.Extensions.Logging;
using Service.Contracts;
using Service.Shared.Records;
using System.Net.Http.Json;

public sealed class ServicesTimeSegmentClient(HttpClient httpClient, ILogger<ServicesTimeSegmentClient> logger) : IServicesTimeSegmentClient
{
    public async Task<Guid> BookSlotAsync(BookTimeSegmentRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/services/time-segments", request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException("This time slot was just booked.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError(
                "ServicesService returned {StatusCode} ({Reason}): {Body}",
                (int)response.StatusCode,
                response.ReasonPhrase,
                body);

            var details = string.IsNullOrWhiteSpace(body)
                ? $"{(int)response.StatusCode} {response.ReasonPhrase}"
                : $"{(int)response.StatusCode} {response.ReasonPhrase}: {body}";

            throw new ArgumentException($"Failed to book time slot ({details})");
        }

        var created = await response.Content.ReadFromJsonAsync<BookedTimeSegmentResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("ServicesService returned an empty time segment response.");

        return created.Id;
    }

    public async Task DeleteSlotAsync(Guid segmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.DeleteAsync($"api/services/time-segments/{segmentId}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Rollback failed to delete time segment {SegmentId}. Status: {Status}", segmentId, response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Rollback error while deleting time segment {SegmentId}", segmentId);
        }
    }
}