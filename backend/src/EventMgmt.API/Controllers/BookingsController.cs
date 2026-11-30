using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using EventMgmt.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
public class BookingsController : ControllerBase
{
    private readonly BookingService _bookings;

    public BookingsController(BookingService bookings) => _bookings = bookings;

    [HttpPost("events/{eventId:guid}/bookings")]
    public async Task<ActionResult<BookEventResponseDto>> BookEvent(Guid eventId, CancellationToken ct)
    {
        var result = await _bookings.BookEventAsync(eventId, User.GetUserId(), ct);
        return Created($"/api/v1/bookings/my", result);
    }

    [HttpDelete("bookings/{bookingId:guid}")]
    public async Task<ActionResult<CancelBookingResponseDto>> CancelBooking(Guid bookingId, CancellationToken ct)
    {
        return Ok(await _bookings.CancelBookingAsync(bookingId, User.GetUserId(), User.GetUserRole(), ct));
    }

    [HttpGet("bookings/my")]
    public async Task<ActionResult<PagedResult<MyBookingDto>>> GetMyBookings(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _bookings.GetMyBookingsAsync(User.GetUserId(), status, page, pageSize, ct));
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpGet("events/{eventId:guid}/bookings")]
    public async Task<ActionResult<EventBookingsResponseDto>> GetEventBookings(
        Guid eventId,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        return Ok(await _bookings.GetEventBookingsAsync(eventId, User.GetUserId(), User.GetUserRole(), status, ct));
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpPatch("bookings/{bookingId:guid}/attendance")]
    public async Task<IActionResult> MarkAttendance(Guid bookingId, MarkAttendanceRequest req, CancellationToken ct)
    {
        await _bookings.MarkAttendanceAsync(bookingId, req.Attended, User.GetUserId(), User.GetUserRole(), ct);
        return Ok(new { bookingId, req.Attended });
    }
}
