namespace Service.Shared.DataTransferObjects
{
    public sealed record DoctorProfileCreationDto
    {
        public string UserId { get; set; } = string.Empty;
        public string? Specialty { get; init; }
        public int? RoomNumber { get; init; }
        public int? AppointmentDuration { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
    }
}
