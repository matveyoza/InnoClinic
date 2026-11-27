namespace Service.Shared.DataTransferObjects
{
    public sealed record DoctorProfileDto
    {
        public Guid Id { get; init; }
        public Guid UserId { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Specialty { get; init; } = string.Empty;
        public int RoomNumber { get; init; }
        public int AppointmentDuration { get; init; }
    }
}
