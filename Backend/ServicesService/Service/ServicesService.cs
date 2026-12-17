using AutoMapper;
using Entities.Contracts;
using Entities.Models;
using Entities.Shared;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Contracts;
using Service.Shared.DataTransferObjects;

namespace Service
{
    public class ServicesService : IServicesService
    {
        private readonly IServicesRepository _repository;
        private readonly IMapper _mapper;
        private readonly ILogger<ServicesService> _logger;
        private readonly TimeProvider _timeProvider;

        public ServicesService(IServicesRepository repository, IMapper mapper, ILogger<ServicesService> logger, TimeProvider timeProvider)
        {
            _repository = repository;
            _mapper = mapper;
            _logger = logger;
            _timeProvider = timeProvider;
        }

        public async Task<Result<IEnumerable<BookedTimeSegmentDto>>> GetDoctorBookedSegmentsAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default)
        {
            var segments = await _repository.GetByDoctorIdAsync(doctorId, date, cancellationToken);

            var segmentDtos = _mapper.Map<IEnumerable<BookedTimeSegmentDto>>(segments);

            return Result<IEnumerable<BookedTimeSegmentDto>>.Success(segmentDtos, statusCode: StatusCodes.Status200OK);
        }

        public async Task<Result<BookedTimeSegmentDto>> BookTimeSegmentAsync(BookTimeSegmentDto dto, CancellationToken cancellationToken = default)
        {
            var appointmentStart = dto.Date.ToDateTime(dto.StartTime);
            if (appointmentStart <= _timeProvider.GetLocalNow().DateTime)
                return Result<BookedTimeSegmentDto>.Failure("Cannot book a time segment in the past.", statusCode: StatusCodes.Status400BadRequest);

            var doctorProfile = await _repository.GetDoctorProfileByUserIdAsync(dto.DoctorId, cancellationToken);
            if (doctorProfile is null)
                return Result<BookedTimeSegmentDto>.Failure("Doctor profile not found.", statusCode: StatusCodes.Status404NotFound);

            var isOverlapping = await _repository.HasOverlapAsync(dto.DoctorId, dto.Date, dto.StartTime, doctorProfile.AppointmentDuration, cancellationToken);

            if (isOverlapping)
                return Result<BookedTimeSegmentDto>.Failure("This time segment is already booked.", statusCode: StatusCodes.Status409Conflict);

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

                return Result<BookedTimeSegmentDto>.Failure("This time segment is already booked.", statusCode: StatusCodes.Status409Conflict);
            }

            var createdDto = _mapper.Map<BookedTimeSegmentDto>(segment);
            return Result<BookedTimeSegmentDto>.Success(createdDto, statusCode: StatusCodes.Status201Created);
        }

        public async Task<Result<IEnumerable<DoctorProfileDto>>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default)
        {
            var profiles = await _repository.GetAllDoctorProfilesAsync(cancellationToken);
            var profilesDto = _mapper.Map<IEnumerable<DoctorProfileDto>>(profiles);

            return Result<IEnumerable<DoctorProfileDto>>.Success(profilesDto, StatusCodes.Status200OK);
        }

        public async Task<Result> CreateDoctorProfileAsync(CreateDoctorProfileDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.AppointmentDuration <= 0)
                return Result.Failure("Appointment duration must be greater than zero.", statusCode: StatusCodes.Status400BadRequest);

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
                return Result.Failure("Doctor profile creation failed.", statusCode: StatusCodes.Status400BadRequest);
            }

            return Result.Success(statusCode: StatusCodes.Status201Created);
        }

        public async Task<Result> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var deleted = await _repository.DeleteDoctorProfileByUserIdAsync(id, cancellationToken);
            if (!deleted)
                return Result.Failure($"Doctor profile {id} not found.", statusCode: StatusCodes.Status404NotFound);

            return Result.Success(statusCode: StatusCodes.Status204NoContent);
        }

        public async Task<Result> DeleteTimeSegmentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var deleted = await _repository.DeleteTimeSegmentAsync(id, cancellationToken);
            if (!deleted)
                return Result.Failure($"Time segment {id} not found.", statusCode: StatusCodes.Status404NotFound);

            await _repository.SaveChangesAsync(cancellationToken);
            return Result.Success(statusCode: StatusCodes.Status204NoContent);
        }
    }
}