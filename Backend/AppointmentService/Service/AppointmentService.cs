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
                throw new BadRequestException("Invalid appointment date or time format.");

            if (dateOnly.ToDateTime(timeOnly) <= DateTime.Now)
                throw new BadRequestException("Appointment date and time must be in the future.");

            var bookedSegmentId = await _servicesClient.BookSlotAsync(new BookTimeSegmentRequest(appointment.DoctorId, dateOnly, timeOnly), cancellationToken);

            try
            {
                appointment.TimeSegmentId = bookedSegmentId;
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

            if (appointment.TimeSegmentId.HasValue && appointment.TimeSegmentId.Value != Guid.Empty)
            {
                await _servicesClient.DeleteSlotAsync(appointment.TimeSegmentId.Value, cancellationToken);
            }

            await _repository.DeleteAppointmentAsync(appointment, cancellationToken);
        }

        public async Task<AppointmentDto> RebookAppointmentAsync(Guid oldAppointmentId, Guid currentUserId, string role, string currentUserName, AppointmentForCreationDto newAppointmentRequest,
    CancellationToken cancellationToken = default)
        {
            var existingAppointment = await _repository.GetByIdAsync(oldAppointmentId, cancellationToken);
            if (existingAppointment is null)
                throw new NotFoundException($"Appointment with id '{oldAppointmentId}' was not found.");

            switch (role)
            {
                case AppRoles.Patient:
                    if (existingAppointment.PatientId != currentUserId)
                        throw new ForbiddenException("You can only re-book your own appointments.");
                    break;

                case AppRoles.Admin:
                    break;

                case AppRoles.Doctor:
                    throw new ForbiddenException("Doctors are not allowed to re-book appointments.");

                default:
                    throw new UnauthorizedException("Invalid role.");
            }

            if (!DateOnly.TryParse(newAppointmentRequest.Date.ToString(), out var dateOnly) || !TimeOnly.TryParse(newAppointmentRequest.Time.ToString(), out var timeOnly))
                throw new BadRequestException("Invalid appointment date or time format.");

            if (dateOnly.ToDateTime(timeOnly) <= DateTime.Now)
                throw new BadRequestException("Appointment date and time must be in the future.");

            var newAppointment = _mapper.Map<Appointment>(newAppointmentRequest);

            if (role == AppRoles.Patient)
            {
                newAppointment.PatientId = currentUserId;
                newAppointment.PatientName = currentUserName;
            }
            else
            {
                newAppointment.PatientId = newAppointmentRequest.PatientId != Guid.Empty ? newAppointmentRequest.PatientId : existingAppointment.PatientId;
                newAppointment.PatientName = !string.IsNullOrWhiteSpace(newAppointmentRequest.PatientName) ? newAppointmentRequest.PatientName : existingAppointment.PatientName;
            }

            var bookedSegmentId = await _servicesClient.BookSlotAsync(new BookTimeSegmentRequest(newAppointment.DoctorId, dateOnly, timeOnly), cancellationToken);

            try
            {
                newAppointment.TimeSegmentId = bookedSegmentId;
                newAppointment.Status = AppointmentStatus.Upcoming;
                newAppointment.CreatedAtUtc = DateTime.UtcNow;

                await _repository.CreateAppointmentAsync(newAppointment, cancellationToken);
            }
            catch
            {
                await _servicesClient.DeleteSlotAsync(bookedSegmentId, cancellationToken);
                throw;
            }

            try
            {
                if (existingAppointment.TimeSegmentId.HasValue && existingAppointment.TimeSegmentId.Value != Guid.Empty)
                {
                    await _servicesClient.DeleteSlotAsync(existingAppointment.TimeSegmentId.Value, cancellationToken);
                }

                await _repository.DeleteAppointmentAsync(existingAppointment, cancellationToken);
            }
            catch
            {
                await _repository.DeleteAppointmentAsync(newAppointment, cancellationToken);
                await _servicesClient.DeleteSlotAsync(bookedSegmentId, cancellationToken);
                throw;
            }

            return _mapper.Map<AppointmentDto>(newAppointment);
        }
    }
}