using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Persistense.Extensions;

namespace Repository.Persistense
{
    public class ServicesDbContext : DbContext
    {
        public ServicesDbContext(DbContextOptions<ServicesDbContext> options) : base(options)
        {
        }

        public DbSet<BookedTimeSegment> BookedTimeSegments => Set<BookedTimeSegment>();
        public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ConfigureBookedTimeSegments();
            modelBuilder.ConfigureDoctorProfiles();
        }
    }
}