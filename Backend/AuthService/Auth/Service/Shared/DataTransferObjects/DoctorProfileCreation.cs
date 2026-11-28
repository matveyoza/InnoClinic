namespace Service.Shared.DataTransferObjects
{
    public sealed record DoctorProfileCreation
    {
        public string? Specialty { get; set; }
        public int? RoomNumber { get; set; }
        public int? AppointmentDuration { get; set; }
    }
}
