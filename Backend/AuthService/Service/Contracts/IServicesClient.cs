using Service.Shared.DataTransferObjects;

namespace Service.Contracts
{
    public interface IServicesClient
    {
        Task<bool> CreateDoctorProfileAsync(DoctorProfileCreationDto doctorDto, CancellationToken cancellationToken = default);
        Task<bool> DeleteDoctorProfileAsync(Guid userId);
    }
}
