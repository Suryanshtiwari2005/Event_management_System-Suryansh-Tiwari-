using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventMgmt.Infrastructure.Services;

public class EventReminderBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EventReminderBackgroundService> _logger;

    public EventReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<EventReminderBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendUpcomingRemindersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing event reminders.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task SendUpcomingRemindersAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var hoursSetting = await db.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "ReminderHoursBeforeEvent", ct);
        var hours = int.TryParse(hoursSetting?.Value, out var h) ? h : 24;

        var now = DateTime.UtcNow;
        var windowEnd = now.AddHours(hours);

        var upcomingEvents = await db.Events
            .Include(e => e.Bookings)
            .Where(e => e.Status == EventStatus.Published
                && !e.ReminderSent
                && e.StartDateTime > now
                && e.StartDateTime <= windowEnd)
            .ToListAsync(ct);

        foreach (var ev in upcomingEvents)
        {
            var confirmedUsers = ev.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed)
                .Select(b => b.ParticipantId)
                .Distinct();

            foreach (var userId in confirmedUsers)
            {
                db.Notifications.Add(new Notification
                {
                    UserId = userId,
                    EventId = ev.Id,
                    Type = NotificationType.EventReminder,
                    Title = $"Reminder: {ev.Title}",
                    Message = $"Your event '{ev.Title}' starts on {ev.StartDateTime:dd MMM yyyy HH:mm} UTC at {ev.Location}.",
                    CreatedAt = DateTime.UtcNow
                });
            }

            ev.ReminderSent = true;
        }

        if (upcomingEvents.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
