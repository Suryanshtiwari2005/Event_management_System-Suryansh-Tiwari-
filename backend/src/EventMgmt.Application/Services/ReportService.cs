using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Application.Services;

public class ReportService
{
    private readonly IAppDbContext _db;

    public ReportService(IAppDbContext db) => _db = db;

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(
        Guid currentUserId,
        string currentUserRole,
        CancellationToken ct = default)
    {
        var eventsQuery = _db.Events
            .AsNoTracking()
            .Include(e => e.Bookings)
            .AsQueryable();

        if (currentUserRole != UserRoles.SuperAdmin)
            eventsQuery = eventsQuery.Where(e => e.OrganiserId == currentUserId);

        var events = await eventsQuery.ToListAsync(ct);
        var now = DateTime.UtcNow;

        var totalEvents = events.Count;
        var publishedEvents = events.Count(e => e.Status == EventStatus.Published);
        var upcomingEvents = events.Count(e => e.Status == EventStatus.Published && e.StartDateTime > now);
        var totalConfirmed = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed));
        var totalWaitlisted = events.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted));

        var publishedOrCompleted = events.Where(e => e.Status == EventStatus.Published || e.Status == EventStatus.Completed).ToList();
        var totalCapacity = publishedOrCompleted.Sum(e => e.Capacity);
        var confirmedInActive = publishedOrCompleted.Sum(e => e.Bookings.Count(b => b.Status == BookingStatus.Confirmed));
        var avgOccupancy = totalCapacity > 0
            ? Math.Round((double)confirmedInActive / totalCapacity * 100, 1)
            : 0;

        var totalParticipants = currentUserRole == UserRoles.SuperAdmin
            ? await _db.Users.CountAsync(ct)
            : events.SelectMany(e => e.Bookings).Where(b => b.Status == BookingStatus.Confirmed).Select(b => b.ParticipantId).Distinct().Count();

        return new DashboardStatsDto(
            totalEvents,
            publishedEvents,
            upcomingEvents,
            totalConfirmed,
            totalWaitlisted,
            avgOccupancy,
            totalParticipants
        );
    }

    public async Task<IReadOnlyList<AttendanceReportRowDto>> GetAttendanceReportAsync(
        Guid currentUserId,
        string currentUserRole,
        int? categoryId,
        CancellationToken ct = default)
    {
        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (currentUserRole != UserRoles.SuperAdmin)
            query = query.Where(e => e.OrganiserId == currentUserId);

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        var events = await query.OrderByDescending(e => e.StartDateTime).ToListAsync(ct);

        return events.Select(e =>
        {
            var confirmed = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
            var waitlisted = e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);
            var cancelled = e.Bookings.Count(b => b.Status == BookingStatus.Cancelled);
            var attended = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed && b.Attended);
            var occupancy = e.Capacity > 0 ? Math.Round((double)confirmed / e.Capacity * 100, 1) : 0;

            return new AttendanceReportRowDto(
                e.Id,
                e.Title,
                e.Category?.Name ?? string.Empty,
                e.StartDateTime,
                e.Status.ToString(),
                e.Capacity,
                confirmed,
                waitlisted,
                cancelled,
                attended,
                occupancy
            );
        }).ToList();
    }
}
