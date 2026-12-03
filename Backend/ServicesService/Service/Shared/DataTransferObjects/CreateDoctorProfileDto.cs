namespace Service.Shared.DataTransferObjects
{
    public sealed record CreateDoctorProfileDto
    {
        public Guid UserId { get; init; }
        public string Specialty { get; init; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public int RoomNumber { get; init; }
        public int AppointmentDuration { get; init; }
    }
}
