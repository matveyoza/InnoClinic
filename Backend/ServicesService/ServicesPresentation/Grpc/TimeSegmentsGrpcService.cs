using Grpc.Core;
using InnoClinic.Grpc.TimeSegments;
using InnoClinic.Shared.Constants;
using Microsoft.AspNetCore.Authorization;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using System.Globalization;

namespace ServicesPresentation.Grpc;

[Authorize]
public sealed class TimeSegmentsGrpcService(IServicesService servicesService) : TimeSegmentsGrpc.TimeSegmentsGrpcBase
{
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
    public override async Task<BookTimeSegmentGrpcResponse> BookTimeSegment(BookTimeSegmentGrpcRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.DoctorId, out var doctorId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid doctor_id."));

        if (!DateOnly.TryParse(request.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid date format."));

        if (!TimeOnly.TryParse(request.StartTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out var startTime))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid start_time format."));

        var dto = new BookTimeSegmentDto
        {
            DoctorId = doctorId,
            Date = date,
            StartTime = startTime
        };

        var result = await servicesService.BookTimeSegmentAsync(dto, context.CancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            var statusCode = result.StatusCode switch
            {
                StatusCodes.Status400BadRequest => StatusCode.InvalidArgument,
                StatusCodes.Status404NotFound => StatusCode.NotFound,
                StatusCodes.Status409Conflict => StatusCode.AlreadyExists,
                _ => StatusCode.Internal
            };

            throw new RpcException(new Status(statusCode, result.ErrorMessage ?? "Failed to book time segment."));
        }

        return new BookTimeSegmentGrpcResponse
        {
            Id = result.Value.Id.ToString()
        };
    }
    [Authorize(Roles = $"{AppRoles.Patient},{AppRoles.Admin}")]
    public override async Task<DeleteTimeSegmentGrpcResponse> DeleteTimeSegment(DeleteTimeSegmentGrpcRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.Id, out var segmentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid id."));

        var result = await servicesService.DeleteTimeSegmentAsync(segmentId, context.CancellationToken);

        if (!result.IsSuccess)
        {
            var statusCode = result.StatusCode == StatusCodes.Status404NotFound ? StatusCode.NotFound : StatusCode.Internal;

            throw new RpcException(new Status(statusCode, result.ErrorMessage ?? "Failed to delete time segment."));
        }

        return new DeleteTimeSegmentGrpcResponse();
    }
}