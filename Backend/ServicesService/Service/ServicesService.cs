using AutoMapper;
using Entities.Contracts;
using Entities.Models;
using Entities.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using Service.Shared.DataTransferObjects;
using System.Security.Claims;

namespace Service
{
    public class ServicesService : IServicesService
    {
        private readonly IServicesRepository _repository;
        private readonly IMapper _mapper;
        private readonly ILogger<ServicesService> _logger;

        public ServicesService(IServicesRepository repository, IMapper mapper, ILogger<ServicesService> logger)
        {
            _repository = repository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IEnumerable<BookedTimeSegmentDto>> GetDoctorBookedSegmentsAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default)
        {
            var segments = await _repository.GetByDoctorIdAsync(doctorId, date, cancellationToken);

            return _mapper.Map<IEnumerable<BookedTimeSegmentDto>>(segments);
        }

        public async Task<Result<BookedTimeSegmentDto>> BookTimeSegmentAsync(BookTimeSegmentDto dto, CancellationToken cancellationToken = default)
        {
            var appointmentStart = dto.Date.ToDateTime(dto.StartTime);
            if (appointmentStart <= DateTime.Now)
                return Result.Failure<BookedTimeSegmentDto>(new Error("BadRequest", "Cannot book a time segment in the past."));

            var doctorProfile = await _repository.GetDoctorProfileByUserIdAsync(dto.DoctorId, cancellationToken);
            if (doctorProfile is null)
                return Result.Failure<BookedTimeSegmentDto>(new Error("BadRequest", "Doctor profile not found."));

            var isOverlapping = await _repository.HasOverlapAsync(dto.DoctorId, dto.Date, dto.StartTime, doctorProfile.AppointmentDuration, cancellationToken);

            if (isOverlapping)
                return Result.Failure<BookedTimeSegmentDto>(new Error("Conflict", "This time segment is already booked."));

            var segment = _mapper.Map<BookedTimeSegment>(dto);
            segment.Id = Guid.NewGuid();

            _repository.AddBookedSegment(segment);

            try
            {
                await _repository.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Duplicate or conflicting time segment for DoctorId {DoctorId} on {Date} at {StartTime}", dto.DoctorId, dto.Date, dto.StartTime);

                return Result.Failure<BookedTimeSegmentDto>(new Error("Conflict", "This time segment is already booked."));
            }

            var createdDto = _mapper.Map<BookedTimeSegmentDto>(segment);
            return Result.Success(createdDto);
        }

        public async Task<IEnumerable<DoctorProfileDto>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default)
        {
            var profiles = await _repository.GetAllDoctorProfilesAsync(cancellationToken);
            return _mapper.Map<IEnumerable<DoctorProfileDto>>(profiles);
        }

        public async Task<Result> CreateDoctorProfileAsync(CreateDoctorProfileDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.AppointmentDuration <= 0)
                return Result.Failure(new Error("BadRequest", "Appointment duration must be greater than zero."));

            var profile = _mapper.Map<DoctorProfile>(dto);
            profile.Id = Guid.NewGuid();

            try
            {
                _repository.AddDoctorProfile(profile);
                await _repository.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to create doctor profile for UserId {UserId}", dto.UserId);
                return Result.Failure(new Error("BadRequest", "Doctor profile creation failed."));
            }

            return Result.Success();
        }

        public async Task<Result> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _repository.DeleteDoctorProfileByUserIdAsync(id, cancellationToken);
            if (!deleted)
                return Result.Failure(new Error("NotFound", $"Doctor profile {id} not found."));

            return Result.Success();
        }

        public async Task<Result> DeleteTimeSegmentAsync(Guid id, ClaimsPrincipal? user = null, CancellationToken cancellationToken = default)
        {
            var deleted = await _repository.DeleteTimeSegmentAsync(id, cancellationToken);
            if (!deleted)
                return Result.Failure(new Error("NotFound", $"Time segment {id} not found."));

            await _repository.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
    }
}
