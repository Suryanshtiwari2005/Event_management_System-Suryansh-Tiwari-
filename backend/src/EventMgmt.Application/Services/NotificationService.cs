using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Application.Services;

public class NotificationService
{
    private readonly IAppDbContext _db;

    public NotificationService(IAppDbContext db) => _db = db;

    public async Task CreateAsync(Guid userId, Guid? eventId, NotificationType type, string title, string message, CancellationToken ct = default)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            EventId = eventId,
            Type = type,
            Title = title,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<NotificationsResponseDto> GetForUserAsync(Guid userId, bool unreadOnly = false, CancellationToken ct = default)
    {
        var baseQuery = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var unreadCount = await baseQuery.CountAsync(n => !n.IsRead, ct);

        if (unreadOnly)
            baseQuery = baseQuery.Where(n => !n.IsRead);

        var items = await baseQuery
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new NotificationDto(
                n.Id,
                n.EventId,
                n.Type.ToString(),
                n.Title,
                n.Message,
                n.IsRead,
                n.CreatedAt))
            .ToListAsync(ct);

        return new NotificationsResponseDto(items, unreadCount);
    }

    public async Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct = default)
    {
        var notif = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId, ct)
            ?? throw new NotFoundException("Notification not found.");

        if (notif.UserId != userId)
            throw new ForbiddenException("You cannot modify another user's notification.");

        notif.IsRead = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(Guid userId, CancellationToken ct = default)
    {
        var unread = await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var n in unread)
            n.IsRead = true;

        await _db.SaveChangesAsync(ct);
    }
}
