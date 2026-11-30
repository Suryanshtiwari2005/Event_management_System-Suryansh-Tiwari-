using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Application.Services;

public class EventService
{
    private readonly IAppDbContext _db;

    public EventService(IAppDbContext db) => _db = db;

    public async Task<PagedResult<EventSummaryDto>> GetEventsAsync(
        Guid currentUserId,
        string currentUserRole,
        string? search,
        int? categoryId,
        string? status,
        int page = 1,
        int pageSize = 12,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (currentUserRole != UserRoles.SuperAdmin)
        {
            query = query.Where(e => e.Status == EventStatus.Published);
        }
        else if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EventStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(e => e.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(e =>
                e.Title.ToLower().Contains(term) ||
                e.Description.ToLower().Contains(term) ||
                e.Location.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        var totalCount = await query.CountAsync(ct);

        var events = await query
            .OrderBy(e => e.StartDateTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = events.Select(e => MapToDto(e, currentUserId)).ToList();
        return new PagedResult<EventSummaryDto>(items, totalCount, page, pageSize);
    }

    public async Task<PagedResult<EventSummaryDto>> GetMyOrganisedEventsAsync(
        Guid organiserId,
        string currentUserRole,
        string? status,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .AsQueryable();

        if (currentUserRole != UserRoles.SuperAdmin)
            query = query.Where(e => e.OrganiserId == organiserId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<EventStatus>(status, true, out var parsedStatus))
            query = query.Where(e => e.Status == parsedStatus);

        var totalCount = await query.CountAsync(ct);
        var events = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<EventSummaryDto>(
            events.Select(e => MapToDto(e, organiserId)).ToList(),
            totalCount,
            page,
            pageSize);
    }

    public async Task<EventSummaryDto> GetByIdAsync(Guid id, Guid currentUserId, string currentUserRole, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organiser)
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        if (ev.Status == EventStatus.Draft && currentUserRole != UserRoles.SuperAdmin && ev.OrganiserId != currentUserId)
            throw new ForbiddenException("This event is not published yet.");

        return MapToDto(ev, currentUserId);
    }

    public async Task<EventSummaryDto> CreateAsync(Guid organiserId, CreateEventRequest req, CancellationToken ct = default)
    {
        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == req.CategoryId && c.IsActive, ct);
        if (!categoryExists)
            throw new BadRequestException("Invalid or inactive category.");

        if (req.EndDateTime <= req.StartDateTime)
            throw new BadRequestException("End date/time must be after start date/time.");

        if (req.Capacity <= 0)
            throw new BadRequestException("Capacity must be greater than zero.");

        var ev = new Event
        {
            Title = req.Title.Trim(),
            Description = req.Description.Trim(),
            CategoryId = req.CategoryId,
            OrganiserId = organiserId,
            Location = req.Location.Trim(),
            BannerUrl = req.BannerUrl?.Trim(),
            StartDateTime = req.StartDateTime.ToUniversalTime(),
            EndDateTime = req.EndDateTime.ToUniversalTime(),
            Capacity = req.Capacity,
            Status = EventStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(ev.Id, organiserId, UserRoles.EventOrganiser, ct);
    }

    public async Task<EventSummaryDto> UpdateAsync(Guid id, Guid currentUserId, string currentUserRole, UpdateEventRequest req, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        EnsureCanManage(ev, currentUserId, currentUserRole);

        if (ev.Status == EventStatus.Cancelled)
            throw new BadRequestException("Cancelled events cannot be edited.");

        var confirmedCount = ev.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        if (req.Capacity < confirmedCount)
            throw new BadRequestException($"Capacity cannot be less than current confirmed bookings ({confirmedCount}).");

        if (req.EndDateTime <= req.StartDateTime)
            throw new BadRequestException("End date/time must be after start date/time.");

        ev.Title = req.Title.Trim();
        ev.Description = req.Description.Trim();
        ev.CategoryId = req.CategoryId;
        ev.Location = req.Location.Trim();
        ev.BannerUrl = req.BannerUrl?.Trim();
        ev.StartDateTime = req.StartDateTime.ToUniversalTime();
        ev.EndDateTime = req.EndDateTime.ToUniversalTime();
        ev.Capacity = req.Capacity;
        ev.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return await GetByIdAsync(ev.Id, currentUserId, currentUserRole, ct);
    }

    public async Task PublishAsync(Guid id, Guid currentUserId, string currentUserRole, CancellationToken ct = default)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        EnsureCanManage(ev, currentUserId, currentUserRole);

        if (ev.Status != EventStatus.Draft)
            throw new BadRequestException("Only Draft events can be published.");

        ev.Status = EventStatus.Published;
        ev.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelAsync(Guid id, Guid currentUserId, string currentUserRole, string? reason, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        EnsureCanManage(ev, currentUserId, currentUserRole);

        if (ev.Status == EventStatus.Cancelled)
            throw new BadRequestException("Event is already cancelled.");

        ev.Status = EventStatus.Cancelled;
        ev.UpdatedAt = DateTime.UtcNow;

        var activeBookings = ev.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Waitlisted)
            .ToList();

        foreach (var booking in activeBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = DateTime.UtcNow;
            booking.WaitlistPosition = null;

            _db.Notifications.Add(new Notification
            {
                UserId = booking.ParticipantId,
                EventId = ev.Id,
                Type = NotificationType.EventCancelled,
                Title = $"Event Cancelled: {ev.Title}",
                Message = string.IsNullOrWhiteSpace(reason)
                    ? $"The event '{ev.Title}' has been cancelled by the organiser."
                    : $"The event '{ev.Title}' has been cancelled. Reason: {reason}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, string currentUserRole, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException("Event not found.");

        EnsureCanManage(ev, currentUserId, currentUserRole);

        if (ev.Status != EventStatus.Draft || ev.Bookings.Any())
            throw new BadRequestException("Only Draft events with no bookings can be deleted.");

        _db.Events.Remove(ev);
        await _db.SaveChangesAsync(ct);
    }

    private static void EnsureCanManage(Event ev, Guid currentUserId, string currentUserRole)
    {
        if (currentUserRole != UserRoles.SuperAdmin && ev.OrganiserId != currentUserId)
            throw new ForbiddenException("You can only manage events you created.");
    }

    private static EventSummaryDto MapToDto(Event e, Guid currentUserId)
    {
        var confirmedCount = e.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        var waitlistCount = e.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);
        var myBooking = e.Bookings.FirstOrDefault(b =>
            b.ParticipantId == currentUserId && b.Status != BookingStatus.Cancelled);

        return new EventSummaryDto(
            e.Id,
            e.Title,
            e.Description,
            e.CategoryId,
            e.Category?.Name ?? string.Empty,
            e.OrganiserId,
            e.Organiser?.FullName ?? string.Empty,
            e.Location,
            e.BannerUrl,
            e.StartDateTime,
            e.EndDateTime,
            e.Capacity,
            confirmedCount,
            waitlistCount,
            Math.Max(0, e.Capacity - confirmedCount),
            e.Status.ToString(),
            myBooking?.Id,
            myBooking?.Status.ToString(),
            myBooking?.WaitlistPosition
        );
    }
}
