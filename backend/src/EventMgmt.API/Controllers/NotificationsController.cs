using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly NotificationService _notifications;

    public NotificationsController(NotificationService notifications) => _notifications = notifications;

    [HttpGet]
    public async Task<ActionResult<NotificationsResponseDto>> GetNotifications([FromQuery] bool unreadOnly = false, CancellationToken ct = default)
    {
        return Ok(await _notifications.GetForUserAsync(User.GetUserId(), unreadOnly, ct));
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await _notifications.MarkReadAsync(id, User.GetUserId(), ct);
        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await _notifications.MarkAllReadAsync(User.GetUserId(), ct);
        return NoContent();
    }
}
