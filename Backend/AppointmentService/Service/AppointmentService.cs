using AutoMapper;
using Entities.Contracts;
using Entities.Models;
using InnoClinic.Shared.Constants;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using Service.Shared.Records;
using Service.Shared.Exceptions;

namespace Service
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IAppointmentRepository _repository;
        private readonly IMapper _mapper;
        private readonly IServicesTimeSegmentClient _servicesClient;

        public AppointmentService(IAppointmentRepository repository, IMapper mapper, IServicesTimeSegmentClient servicesClient)
        {
            _repository = repository;
            _mapper = mapper;
            _servicesClient = servicesClient;
        }

        public async Task<IEnumerable<AppointmentDto>> GetAppointmentsAsync(Guid userId, string role, CancellationToken cancellationToken)
        {
            var appointments = await _repository.GetAppointmentsByRoleAsync(userId, role, cancellationToken);
            return _mapper.Map<IEnumerable<AppointmentDto>>(appointments);
        }

        public async Task<AppointmentDto> CreateAppointmentAsync(Guid currentUserId, string role, string currentUserName, AppointmentForCreationDto request, CancellationToken cancellationToken = default)
        {
            var appointment = _mapper.Map<Appointment>(request);

            switch (role)
            {
                case AppRoles.Patient:
                    appointment.PatientId = currentUserId;
                    appointment.PatientName = !string.IsNullOrWhiteSpace(currentUserName)
                        ? currentUserName
                        : request.PatientName;
                    break;

                case AppRoles.Admin:
                    appointment.PatientId = request.PatientId;
                    appointment.PatientName = request.PatientName;
                    break;

                case AppRoles.Doctor:
                    throw new ForbiddenException("Doctors are not allowed to create appointments.");

                default:
                    throw new UnauthorizedException("Invalid role.");
            }

            if (!DateOnly.TryParse(request.Date.ToString(), out var dateOnly) || !TimeOnly.TryParse(request.Time.ToString(), out var timeOnly))
            {
                throw new BadRequestException("Invalid appointment date or time format.");
            }

            if (dateOnly.ToDateTime(timeOnly) <= DateTime.Now)
            {
                throw new BadRequestException("Appointment date and time must be in the future.");
            }

            var bookedSegmentId = await _servicesClient.BookSlotAsync(new BookTimeSegmentRequest(appointment.DoctorId, dateOnly, timeOnly), cancellationToken);

            try
            {
                appointment.Status = AppointmentStatus.Upcoming;
                appointment.CreatedAtUtc = DateTime.UtcNow;

                await _repository.CreateAppointmentAsync(appointment, cancellationToken);

                return _mapper.Map<AppointmentDto>(appointment);
            }
            catch
            {
                await _servicesClient.DeleteSlotAsync(bookedSegmentId, cancellationToken);
                throw;
            }
        }

        public async Task DeleteAppointmentAsync(Guid appointmentId, Guid currentUserId, string role, CancellationToken cancellationToken = default)
        {
            var appointment = await _repository.GetByIdAsync(appointmentId, cancellationToken);
            if (appointment is null)
                throw new NotFoundException($"Appointment with id '{appointmentId}' was not found.");

            switch (role)
            {
                case AppRoles.Patient:
                    if (appointment.PatientId != currentUserId)
                        throw new ForbiddenException("You can only delete your own appointments.");
                    break;

                case AppRoles.Admin:
                    break;

                case AppRoles.Doctor:
                    throw new ForbiddenException("Doctors are not allowed to delete appointments.");

                default:
                    throw new UnauthorizedException("Invalid role.");
            }

            await _repository.DeleteAppointmentAsync(appointment, cancellationToken);
        }
    }
}