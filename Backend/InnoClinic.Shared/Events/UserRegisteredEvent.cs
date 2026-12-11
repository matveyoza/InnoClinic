namespace InnoClinic.Shared.Events
{
    public sealed record UserRegisteredEvent
    {
        public string UserId { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
        public string? UserName { get; init; }
        public string Role { get; init; } = string.Empty;
        public string? Specialty { get; init; }
        public int? RoomNumber { get; init; }
        public int? AppointmentDuration { get; init; }
    }
}
