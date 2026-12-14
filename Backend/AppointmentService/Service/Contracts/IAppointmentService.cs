using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IAppointmentService
    {
        Task<IEnumerable<AppointmentDto>> GetAppointmentsAsync(Guid userId, string role, CancellationToken cancellationToken);

        Task<AppointmentDto> CreateAppointmentAsync(Guid currentUserId, string role, string currentUserName, AppointmentForCreationDto request,
            CancellationToken cancellationToken);

        Task DeleteAppointmentAsync(Guid appointmentId, Guid currentUserId, string role, CancellationToken cancellationToken = default);
        Task<AppointmentDto> RebookAppointmentAsync(Guid oldAppointmentId, Guid currentUserId, string role, string currentUserName, AppointmentForCreationDto newAppointmentRequest,
            CancellationToken cancellationToken = default);
    }
}
