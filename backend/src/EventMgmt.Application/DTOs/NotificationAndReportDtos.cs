namespace EventMgmt.Application.DTOs;

public record NotificationDto(
    Guid Id,
    Guid? EventId,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime CreatedAt
);

public record NotificationsResponseDto(
    IReadOnlyList<NotificationDto> Items,
    int UnreadCount
);

public record DashboardStatsDto(
    int TotalEvents,
    int PublishedEvents,
    int UpcomingEvents,
    int TotalConfirmedBookings,
    int TotalWaitlisted,
    double AverageOccupancyPercent,
    int TotalParticipants
);

public record AttendanceReportRowDto(
    Guid EventId,
    string Title,
    string CategoryName,
    DateTime StartDateTime,
    string Status,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int CancelledCount,
    int AttendedCount,
    double OccupancyPercent
);
