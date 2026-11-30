namespace EventMgmt.Application.DTOs;

public record BookEventResponseDto(
    Guid BookingId,
    Guid EventId,
    string Status,
    int? WaitlistPosition
);

public record CancelBookingResponseDto(
    Guid BookingId,
    string Status
);

public record MyBookingDto(
    Guid BookingId,
    Guid EventId,
    string EventTitle,
    string CategoryName,
    string Location,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string EventStatus,
    string Status,
    int? WaitlistPosition,
    DateTime BookedAt,
    DateTime? CancelledAt,
    bool Attended
);

public record EventParticipantDto(
    Guid BookingId,
    Guid ParticipantId,
    string FullName,
    string Email,
    string? Department,
    string Status,
    int? WaitlistPosition,
    DateTime BookedAt,
    bool Attended
);

public record EventBookingsResponseDto(
    IReadOnlyList<EventParticipantDto> Items,
    int ConfirmedCount,
    int WaitlistCount,
    int Capacity
);

public record MarkAttendanceRequest(bool Attended);
