namespace EventMgmt.Domain.Enums;

public static class UserRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string EventOrganiser = "EventOrganiser";
    public const string Participant = "Participant";

    public static readonly string[] All = { SuperAdmin, EventOrganiser, Participant };
}

public enum EventStatus
{
    Draft = 0,
    Published = 1,
    Cancelled = 2,
    Completed = 3
}

public enum BookingStatus
{
    Confirmed = 0,
    Waitlisted = 1,
    Cancelled = 2
}

public enum NotificationType
{
    BookingConfirmed = 0,
    Waitlisted = 1,
    Promoted = 2,
    EventReminder = 3,
    EventCancelled = 4,
    BookingCancelled = 5
}
