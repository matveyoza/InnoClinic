using Entities.Shared;
using Service.Shared.DataTransferObjects;
using System.Security.Claims;

namespace Service.Contracts
{
    public interface IServicesService
    {
        Task<Result<IEnumerable<BookedTimeSegmentDto>>> GetDoctorBookedSegmentsAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default);

        Task<Result<BookedTimeSegmentDto>> BookTimeSegmentAsync(BookTimeSegmentDto dto, CancellationToken cancellationToken = default);
        Task<Result<IEnumerable<DoctorProfileDto>>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default);
        Task<Result> CreateDoctorProfileAsync(CreateDoctorProfileDto dto, CancellationToken cancellationToken = default);
        Task<Result> DeleteDoctorAsync(Guid id, CancellationToken cancellationToken);
        Task<Result> DeleteTimeSegmentAsync(Guid id, ClaimsPrincipal? user = null, CancellationToken cancellationToken = default);
    }
}
