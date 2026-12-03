using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repository.Persistense.Extensions
{
    public static class ModelBuilderExtensions
    {
        public static void ConfigureDoctorProfiles(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DoctorProfile>(entity =>
            {
                entity.Property(e => e.FirstName).IsRequired().HasMaxLength(25);
                entity.Property(e => e.LastName).IsRequired().HasMaxLength(25);
                entity.Property(e => e.Specialty).IsRequired().HasMaxLength(25);
            });
        }
        public static void ConfigureBookedTimeSegments(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BookedTimeSegment>(entity =>
            {
                entity.HasIndex(e => new { e.DoctorId, e.Date, e.StartTime });
            });
        }
    }
}
