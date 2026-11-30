using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Application.Services;

public class BookingService
{
    private readonly IAppDbContext _db;

    public BookingService(IAppDbContext db) => _db = db;

    public async Task<BookEventResponseDto> BookEventAsync(Guid eventId, Guid participantId, CancellationToken ct = default)
    {
        var ev = await _db.Events
            .Include(e => e.Bookings)
            .FirstOrDefaultAsync(e => e.Id == eventId, ct)
            ?? throw new NotFoundException("Event not found.");

        if (ev.Status != EventStatus.Published)
            throw new BadRequestException("Only published events can be booked.");

        if (ev.EndDateTime <= DateTime.UtcNow)
            throw new BadRequestException("Cannot book an event that has already ended.");

        var alreadyBooked = ev.Bookings.Any(b =>
            b.ParticipantId == participantId && b.Status != BookingStatus.Cancelled);
        if (alreadyBooked)
            throw new ConflictException("You are already registered or waitlisted for this event.");

        var confirmedCount = ev.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        BookingStatus status;
        int? waitlistPos = null;

        if (confirmedCount < ev.Capacity)
        {
            status = BookingStatus.Confirmed;
        }
        else
        {
            status = BookingStatus.Waitlisted;
            var maxPos = ev.Bookings
                .Where(b => b.Status == BookingStatus.Waitlisted)
                .Select(b => b.WaitlistPosition ?? 0)
                .DefaultIfEmpty(0)
                .Max();
            waitlistPos = maxPos + 1;
        }

        var booking = new Booking
        {
            EventId = ev.Id,
            ParticipantId = participantId,
            Status = status,
            WaitlistPosition = waitlistPos,
            BookedAt = DateTime.UtcNow
        };

        _db.Bookings.Add(booking);
        _db.Notifications.Add(new Notification
        {
            UserId = participantId,
            EventId = ev.Id,
            Type = status == BookingStatus.Confirmed ? NotificationType.BookingConfirmed : NotificationType.Waitlisted,
            Title = status == BookingStatus.Confirmed
                ? $"Booking Confirmed: {ev.Title}"
                : $"Added to Waitlist: {ev.Title}",
            Message = status == BookingStatus.Confirmed
                ? $"Your seat for '{ev.Title}' on {ev.StartDateTime:dd MMM yyyy HH:mm} UTC is confirmed."
                : $"'{ev.Title}' is currently full. You are #{waitlistPos} on the waitlist.",
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Seat availability changed while booking. Please try again.");
        }

        return new BookEventResponseDto(booking.Id, ev.Id, booking.Status.ToString(), booking.WaitlistPosition);
    }

    public async Task<CancelBookingResponseDto> CancelBookingAsync(
        Guid bookingId,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(b => b.Event)
                .ThenInclude(e => e.Bookings)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw new NotFoundException("Booking not found.");

        var isOwner = booking.ParticipantId == currentUserId;
        var isEventOrganiser = booking.Event.OrganiserId == currentUserId && currentUserRole == UserRoles.EventOrganiser;
        var isAdmin = currentUserRole == UserRoles.SuperAdmin;

        if (!isOwner && !isEventOrganiser && !isAdmin)
            throw new ForbiddenException("You do not have permission to cancel this booking.");

        if (booking.Status == BookingStatus.Cancelled)
            throw new BadRequestException("Booking is already cancelled.");

        var wasConfirmed = booking.Status == BookingStatus.Confirmed;
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = DateTime.UtcNow;
        booking.WaitlistPosition = null;

        _db.Notifications.Add(new Notification
        {
            UserId = booking.ParticipantId,
            EventId = booking.EventId,
            Type = NotificationType.BookingCancelled,
            Title = $"Booking Cancelled: {booking.Event.Title}",
            Message = $"Your registration for '{booking.Event.Title}' has been cancelled.",
            CreatedAt = DateTime.UtcNow
        });

        // Auto-promote earliest waitlisted participant (FIFO) when a Confirmed seat opens
        if (wasConfirmed && booking.Event.Status == EventStatus.Published)
        {
            var waitlisted = booking.Event.Bookings
                .Where(b => b.Status == BookingStatus.Waitlisted && b.Id != booking.Id)
                .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
                .ThenBy(b => b.BookedAt)
                .ToList();

            var nextInLine = waitlisted.FirstOrDefault();
            if (nextInLine != null)
            {
                nextInLine.Status = BookingStatus.Confirmed;
                nextInLine.WaitlistPosition = null;

                _db.Notifications.Add(new Notification
                {
                    UserId = nextInLine.ParticipantId,
                    EventId = booking.EventId,
                    Type = NotificationType.Promoted,
                    Title = $"Seat Confirmed from Waitlist: {booking.Event.Title}",
                    Message = $"A seat opened up! Your waitlist registration for '{booking.Event.Title}' is now Confirmed.",
                    CreatedAt = DateTime.UtcNow
                });

                // Re-index remaining waitlisted positions
                var pos = 1;
                foreach (var remaining in waitlisted.Skip(1))
                {
                    remaining.WaitlistPosition = pos++;
                }
            }
        }
        else if (!wasConfirmed)
        {
            // Re-index waitlist if a waitlisted user cancelled
            var waitlisted = booking.Event.Bookings
                .Where(b => b.Status == BookingStatus.Waitlisted && b.Id != booking.Id)
                .OrderBy(b => b.WaitlistPosition ?? int.MaxValue)
                .ThenBy(b => b.BookedAt)
                .ToList();
            var pos = 1;
            foreach (var remaining in waitlisted)
            {
                remaining.WaitlistPosition = pos++;
            }
        }

        await _db.SaveChangesAsync(ct);
        return new CancelBookingResponseDto(booking.Id, booking.Status.ToString());
    }

    public async Task<PagedResult<MyBookingDto>> GetMyBookingsAsync(
        Guid participantId,
        string? status,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Bookings
            .AsNoTracking()
            .Include(b => b.Event)
                .ThenInclude(e => e.Category)
            .Where(b => b.ParticipantId == participantId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var parsed))
            query = query.Where(b => b.Status == parsed);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(b => b.BookedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new MyBookingDto(
                b.Id,
                b.EventId,
                b.Event.Title,
                b.Event.Category.Name,
                b.Event.Location,
                b.Event.StartDateTime,
                b.Event.EndDateTime,
                b.Event.Status.ToString(),
                b.Status.ToString(),
                b.WaitlistPosition,
                b.BookedAt,
                b.CancelledAt,
                b.Attended
            ))
            .ToListAsync(ct);

        return new PagedResult<MyBookingDto>(items, totalCount, page, pageSize);
    }

    public async Task<EventBookingsResponseDto> GetEventBookingsAsync(
        Guid eventId,
        Guid currentUserId,
        string currentUserRole,
        string? status,
        CancellationToken ct = default)
    {
        var ev = await _db.Events
            .AsNoTracking()
            .Include(e => e.Bookings)
                .ThenInclude(b => b.Participant)
            .FirstOrDefaultAsync(e => e.Id == eventId, ct)
            ?? throw new NotFoundException("Event not found.");

        if (currentUserRole != UserRoles.SuperAdmin && ev.OrganiserId != currentUserId)
            throw new ForbiddenException("You can only view bookings for events you created.");

        var bookingsQuery = ev.Bookings.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var parsed))
            bookingsQuery = bookingsQuery.Where(b => b.Status == parsed);

        var items = bookingsQuery
            .OrderBy(b => b.Status)
            .ThenBy(b => b.WaitlistPosition ?? int.MaxValue)
            .ThenBy(b => b.BookedAt)
            .Select(b => new EventParticipantDto(
                b.Id,
                b.ParticipantId,
                b.Participant.FullName,
                b.Participant.Email ?? string.Empty,
                b.Participant.Department,
                b.Status.ToString(),
                b.WaitlistPosition,
                b.BookedAt,
                b.Attended
            ))
            .ToList();

        var confirmedCount = ev.Bookings.Count(b => b.Status == BookingStatus.Confirmed);
        var waitlistCount = ev.Bookings.Count(b => b.Status == BookingStatus.Waitlisted);

        return new EventBookingsResponseDto(items, confirmedCount, waitlistCount, ev.Capacity);
    }

    public async Task MarkAttendanceAsync(
        Guid bookingId,
        bool attended,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(b => b.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct)
            ?? throw new NotFoundException("Booking not found.");

        if (currentUserRole != UserRoles.SuperAdmin && booking.Event.OrganiserId != currentUserId)
            throw new ForbiddenException("You can only mark attendance for events you created.");

        if (booking.Status != BookingStatus.Confirmed)
            throw new BadRequestException("Attendance can only be marked for confirmed bookings.");

        booking.Attended = attended;
        await _db.SaveChangesAsync(ct);
    }
}
