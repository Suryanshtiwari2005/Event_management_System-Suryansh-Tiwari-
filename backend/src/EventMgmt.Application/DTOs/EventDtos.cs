using EventMgmt.Domain.Enums;

namespace EventMgmt.Application.DTOs;

public record CategoryDto(int Id, string Name, string? Description, bool IsActive);

public record CreateCategoryRequest(string Name, string? Description);

public record UpdateCategoryRequest(string Name, string? Description, bool IsActive);

public record EventSummaryDto(
    Guid Id,
    string Title,
    string Description,
    int CategoryId,
    string CategoryName,
    Guid OrganiserId,
    string OrganiserName,
    string Location,
    string? BannerUrl,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity,
    int ConfirmedCount,
    int WaitlistCount,
    int RemainingSeats,
    string Status,
    Guid? MyBookingId,
    string? MyBookingStatus,
    int? MyWaitlistPosition
);

public record CreateEventRequest(
    string Title,
    string Description,
    int CategoryId,
    string Location,
    string? BannerUrl,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity
);

public record UpdateEventRequest(
    string Title,
    string Description,
    int CategoryId,
    string Location,
    string? BannerUrl,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity
);

public record CancelEventRequest(string? Reason);

public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
