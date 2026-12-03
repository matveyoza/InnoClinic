using Entities.Contracts;
using Entities.Models;
using Microsoft.EntityFrameworkCore;
using Repository.Persistense;

namespace Repository
{
    public class ServicesRepository : IServicesRepository
    {
        private readonly ServicesDbContext _context;

        public ServicesRepository(ServicesDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<BookedTimeSegment>> GetByDoctorIdAsync(Guid doctorId, DateOnly? date = null, CancellationToken cancellationToken = default)
        {
            var query = _context.BookedTimeSegments
                .AsNoTracking()
                .Where(s => s.DoctorId == doctorId);

            if (date.HasValue)
            {
                query = query.Where(s => s.Date == date.Value);
            }

            return await query
                .OrderBy(s => s.Date)
                .ThenBy(s => s.StartTime)
                .ToListAsync(cancellationToken);
        }

        public async Task<DoctorProfile?> GetDoctorProfileByUserIdAsync(Guid userId,CancellationToken cancellationToken = default) =>
            await _context.DoctorProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        public async Task<bool> HasOverlapAsync(Guid doctorId, DateOnly date, TimeOnly startTime, int durationMinutes, CancellationToken cancellationToken = default)
        {
            var startDateTime = date.ToDateTime(startTime);
            var endDateTime = startDateTime.AddMinutes(durationMinutes);

            var previousDate = date.AddDays(-1);
            var nextDate = date.AddDays(1);

            var candidateSegments = await _context.BookedTimeSegments
                .AsNoTracking()
                .Where(s => s.DoctorId == doctorId
                    && (s.Date == previousDate || s.Date == date || s.Date == nextDate))
                .Select(s => new { s.Date, s.StartTime })
                .ToListAsync(cancellationToken);

            return candidateSegments.Any(booked =>
            {
                var bookedStart = booked.Date.ToDateTime(booked.StartTime);
                var bookedEnd = bookedStart.AddMinutes(durationMinutes);

                return bookedStart < endDateTime && startDateTime < bookedEnd;
            });
        }

        public void AddBookedSegment(BookedTimeSegment segment) =>
            _context.BookedTimeSegments.Add(segment);

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
            await _context.SaveChangesAsync(cancellationToken);

        public async Task<IEnumerable<DoctorProfile>> GetAllDoctorProfilesAsync(CancellationToken cancellationToken = default) =>
            await _context.DoctorProfiles.AsNoTracking().ToListAsync(cancellationToken);

        public void AddDoctorProfile(DoctorProfile profile) =>
            _context.DoctorProfiles.Add(profile);

        public async Task<bool> DeleteDoctorProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            var profile = await _context.DoctorProfiles.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

            if (profile is null)
            {
                return false;
            }

            _context.DoctorProfiles.Remove(profile);
            return true;
        }

        public async Task<bool> DeleteTimeSegmentAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var segment = await _context.BookedTimeSegments.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

            if (segment is null)
                return false;

            _context.BookedTimeSegments.Remove(segment);
            return true;
        }
    }
}
