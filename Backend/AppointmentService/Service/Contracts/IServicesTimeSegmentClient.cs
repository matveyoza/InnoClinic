using Service.Shared.Records;

namespace Service.Contracts
{
    public interface IServicesTimeSegmentClient
    {
        Task<Guid> BookSlotAsync(BookTimeSegmentRequest request, CancellationToken cancellationToken = default);
        Task DeleteSlotAsync(Guid segmentId, CancellationToken cancellationToken = default);
    }
}
