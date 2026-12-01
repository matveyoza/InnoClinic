using AutoMapper;
using Entities.Contracts;
using Entities.Models;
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

        public async Task<bool> BookTimeSegmentAsync(BookTimeSegmentDto dto, CancellationToken cancellationToken = default)
        {
            var appointmentStart = dto.Date.ToDateTime(dto.StartTime);
            if (appointmentStart <= DateTime.Now)
                return false;

            var doctorProfile = await _repository.GetDoctorProfileByUserIdAsync(dto.DoctorId, cancellationToken);

            if (doctorProfile is null)
                return false;

            var isOverlapping = await _repository.HasOverlapAsync(dto.DoctorId, dto.Date, dto.StartTime, doctorProfile.AppointmentDuration, cancellationToken);

            if (isOverlapping)
                return false;

            var segment = _mapper.Map<BookedTimeSegment>(dto);
            segment.Id = Guid.NewGuid();

            _repository.AddBookedSegment(segment);
            await _repository.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<IEnumerable<DoctorProfileDto>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default)
        {
            var profiles = await _repository.GetAllDoctorProfilesAsync(cancellationToken);
            return _mapper.Map<IEnumerable<DoctorProfileDto>>(profiles);
        }

        public async Task<bool> CreateDoctorProfileAsync(CreateDoctorProfileDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.AppointmentDuration <= 0)
            {
                return false;
            }

            var profile = _mapper.Map<DoctorProfile>(dto);
            profile.Id = Guid.NewGuid();
            try
            {
                _repository.AddDoctorProfile(profile);
                await _repository.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                return false;
            }

            return true;
        }

        public async Task<bool> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken)
        {
            var result = await _repository.DeleteDoctorProfileByUserIdAsync(id, cancellationToken);

            if (!result)
                return false;

            return true;
        }
    }
}
