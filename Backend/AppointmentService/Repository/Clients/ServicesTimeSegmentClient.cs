using System.Globalization;
using Grpc.Core;
using InnoClinic.Grpc.TimeSegments;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using Service.Shared.Records;

namespace Service.Clients
{
    public sealed class ServicesTimeSegmentClient(TimeSegmentsGrpc.TimeSegmentsGrpcClient grpcClient, ILogger<ServicesTimeSegmentClient> logger) : IServicesTimeSegmentClient
    {
        public async Task<Guid> BookSlotAsync(BookTimeSegmentRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var response = await grpcClient.BookTimeSegmentAsync(
                    new BookTimeSegmentGrpcRequest
                    {
                        DoctorId = request.DoctorId.ToString(),
                        Date = request.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        StartTime = request.StartTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
                    },
                    cancellationToken: cancellationToken);

                if (string.IsNullOrWhiteSpace(response.Id) || !Guid.TryParse(response.Id, out var segmentId))
                {
                    throw new InvalidOperationException("ServicesService returned an empty or invalid time segment response.");
                }

                return segmentId;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.AlreadyExists)
            {
                throw new InvalidOperationException("This time slot was just booked.", ex);
            }
            catch (RpcException ex)
            {
                logger.LogError(ex, "ServicesService returned {StatusCode} ({Detail})", (int)ex.StatusCode, ex.Status.Detail);

                var details = string.IsNullOrWhiteSpace(ex.Status.Detail) ? $"{(int)ex.StatusCode} {ex.StatusCode}" : $"{(int)ex.StatusCode} {ex.StatusCode}: {ex.Status.Detail}";

                throw new ArgumentException($"Failed to book time slot ({details})", ex);
            }
        }

        public async Task DeleteSlotAsync(Guid segmentId, CancellationToken cancellationToken = default)
        {
            try
            {
                await grpcClient.DeleteTimeSegmentAsync(
                    new DeleteTimeSegmentGrpcRequest
                    {
                        Id = segmentId.ToString()
                    },
                    cancellationToken: cancellationToken);
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                logger.LogWarning("Rollback failed to delete time segment {SegmentId}. Status: {Status}", segmentId, ex.StatusCode);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Rollback error while deleting time segment {SegmentId}", segmentId);
            }
        }
    }
}