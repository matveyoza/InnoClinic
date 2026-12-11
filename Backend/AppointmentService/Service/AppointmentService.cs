using AutoMapper;
using Entities.Contracts;
using Entities.Models;
using InnoClinic.Shared.Constants;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using Service.Shared.Records;
using Service.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace Service
{
    public class AppointmentService : IAppointmentService
    {
        private readonly ILogger<AppointmentService> _logger;
        private readonly IAppointmentRepository _repository;
        private readonly IMapper _mapper;
        private readonly IServicesTimeSegmentClient _servicesClient;

        public AppointmentService(IAppointmentRepository repository, IMapper mapper, IServicesTimeSegmentClient servicesClient, ILogger<AppointmentService> logger)
        {
            _repository = repository;
            _mapper = mapper;
            _servicesClient = servicesClient;
            _logger = logger;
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

            if (request.Date.ToDateTime(request.Time) <= DateTime.Now)
                throw new BadRequestException("Appointment date and time must be in the future.");

            var bookedSegmentId = await _servicesClient.BookSlotAsync(new BookTimeSegmentRequest(appointment.DoctorId, request.Date, request.Time), cancellationToken);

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
                try
                {
                    await _servicesClient.DeleteSlotAsync(appointment.TimeSegmentId.Value, cancellationToken);
                }
                catch(Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete time segment for TimeSegmentId {TimeSegmentId.Value}", appointment.TimeSegmentId.Value);
                    throw;
                }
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

            if (newAppointmentRequest.Date.ToDateTime(newAppointmentRequest.Time) <= DateTime.Now)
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

            var bookedSegmentId = await _servicesClient.BookSlotAsync(new BookTimeSegmentRequest(newAppointment.DoctorId, newAppointmentRequest.Date, newAppointmentRequest.Time), cancellationToken);

            try
            {
                newAppointment.TimeSegmentId = bookedSegmentId;
                newAppointment.Status = AppointmentStatus.Upcoming;
                newAppointment.CreatedAtUtc = DateTime.UtcNow;

                await _repository.CreateAppointmentAsync(newAppointment, cancellationToken);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Failed to create appointment for AppointmentId {newAppointment.Id}", newAppointment.Id);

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
            catch(Exception ex)
            {
                _logger.LogError(ex, "Failed to delete old time segment or appointment for Appointment Id {Id}", existingAppointment.Id);
                await _repository.DeleteAppointmentAsync(newAppointment, cancellationToken);
                await _servicesClient.DeleteSlotAsync(bookedSegmentId, cancellationToken);
                throw;
            }

            return _mapper.Map<AppointmentDto>(newAppointment);
        }
    }
}