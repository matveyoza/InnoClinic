using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IServicesService
    {
        Task<IEnumerable<BookedTimeSegmentDto>> GetDoctorBookedSegmentsAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default);

        Task<BookedTimeSegmentDto?> BookTimeSegmentAsync(BookTimeSegmentDto dto, CancellationToken cancellationToken = default);
        Task<IEnumerable<DoctorProfileDto>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default);
        Task<bool> CreateDoctorProfileAsync(CreateDoctorProfileDto dto, CancellationToken cancellationToken = default);
        Task<bool> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken);
        Task DeleteTimeSegmentAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
