namespace Service.Shared.Records
{
    public sealed record BookTimeSegmentRequest(Guid DoctorId, DateOnly Date, TimeOnly StartTime);
}
