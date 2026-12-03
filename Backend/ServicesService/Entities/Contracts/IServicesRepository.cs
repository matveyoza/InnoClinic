using Entities.Models;

namespace Entities.Contracts
{
    public interface IServicesRepository
    {
        Task<IEnumerable<BookedTimeSegment>> GetByDoctorIdAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default);
        Task<DoctorProfile?> GetDoctorProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<bool> HasOverlapAsync(Guid doctorId, DateOnly date, TimeOnly startTime, int durationMinutes, CancellationToken cancellationToken = default);
        void AddBookedSegment(BookedTimeSegment segment);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<DoctorProfile>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default);
        void AddDoctorProfile(DoctorProfile profile);
        Task<bool> DeleteDoctorProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
        Task<bool> DeleteTimeSegmentAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
