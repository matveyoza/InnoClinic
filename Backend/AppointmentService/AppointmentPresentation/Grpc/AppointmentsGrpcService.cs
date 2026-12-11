using System.Globalization;
using AppointmentPresentation.Extensions;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using Service.Shared.Exceptions;

namespace AppointmentPresentation.Grpc;

[Authorize]
public class AppointmentsGrpcService : AppointmentsGrpc.AppointmentsGrpcBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsGrpcService(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    public override async Task<RebookAppointmentResponse> RebookAppointmentAsync(RebookAppointmentRequest request, ServerCallContext context)
    {
        var httpContext = context.GetHttpContext();
        var cancellationToken = context.CancellationToken;

        if (!Guid.TryParse(request.OldAppointmentId, out var oldAppointmentId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid old_appointment_id."));

        if (!Guid.TryParse(request.DoctorId, out var doctorId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid doctor_id."));

        if (!DateOnly.TryParse(request.Date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid date format."));

        if (!TimeOnly.TryParse(request.Time, CultureInfo.InvariantCulture, DateTimeStyles.None, out var timeOnly))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid time format."));

        if (!Guid.TryParse(request.PatientId, out var parsedPatientId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Patient Id."));

        var dto = new AppointmentForCreationDto
        {
            DoctorId = doctorId,
            DoctorName = request.DoctorName,
            DoctorSpecialty = request.DoctorSpecialty,
            Room = request.Room,
            Date = dateOnly,
            Time = timeOnly,
            PatientId = parsedPatientId,
            PatientName = request.PatientName
        };

        try
        {
            var created = await _appointmentService.RebookAppointmentAsync(oldAppointmentId, httpContext.User.GetUserId(), httpContext.User.GetRole(), httpContext.User.GetUserName(),
                dto, cancellationToken);

            return new RebookAppointmentResponse
            {
                Id = created.Id.ToString(),
                DoctorId = created.DoctorId.ToString(),
                DoctorName = created.DoctorName,
                DoctorSpecialty = created.DoctorSpecialty,
                Room = created.Room,
                PatientId = created.PatientId.ToString(),
                PatientName = created.PatientName,
                Date = created.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Time = created.Time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                Status = created.Status.ToString()
            };
        }
        catch (NotFoundException ex)
        {
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
        catch (ForbiddenException ex)
        {
            throw new RpcException(new Status(StatusCode.PermissionDenied, ex.Message));
        }
        catch (UnauthorizedException ex)
        {
            throw new RpcException(new Status(StatusCode.Unauthenticated, ex.Message));
        }
        catch (BadRequestException ex)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, ex.Message));
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }
}