namespace InnoClinic.Shared.Events
{
    public sealed record ProfileUpdatedEvent
    {
        public string UserId { get; init; } = string.Empty;
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
        public string? AvatarUrl { get; init; }
        public string? Specialty { get; init; }
        public int? RoomNumber { get; init; }
    }
}
