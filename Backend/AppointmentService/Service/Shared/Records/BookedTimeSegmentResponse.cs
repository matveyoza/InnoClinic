namespace Service.Shared.Records
{
    public sealed record BookedTimeSegmentResponse(Guid Id, Guid DoctorId, DateOnly Date, TimeOnly StartTime);
}
