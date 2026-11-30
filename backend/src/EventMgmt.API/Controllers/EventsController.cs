using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using EventMgmt.Domain.Enums;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/events")]
public class EventsController : ControllerBase
{
    private readonly EventService _events;
    private readonly IValidator<CreateEventRequest> _createValidator;
    private readonly IValidator<UpdateEventRequest> _updateValidator;

    public EventsController(
        EventService events,
        IValidator<CreateEventRequest> createValidator,
        IValidator<UpdateEventRequest> updateValidator)
    {
        _events = events;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<EventSummaryDto>>> GetEvents(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
    {
        return Ok(await _events.GetEventsAsync(User.GetUserId(), User.GetUserRole(), search, categoryId, status, page, pageSize, ct));
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpGet("my-organised")]
    public async Task<ActionResult<PagedResult<EventSummaryDto>>> GetMyOrganised(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _events.GetMyOrganisedEventsAsync(User.GetUserId(), User.GetUserRole(), status, page, pageSize, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventSummaryDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await _events.GetByIdAsync(id, User.GetUserId(), User.GetUserRole(), ct));
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpPost]
    public async Task<ActionResult<EventSummaryDto>> Create(CreateEventRequest req, CancellationToken ct)
    {
        await _createValidator.ValidateAndThrowAsync(req, ct);
        var created = await _events.CreateAsync(User.GetUserId(), req, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventSummaryDto>> Update(Guid id, UpdateEventRequest req, CancellationToken ct)
    {
        await _updateValidator.ValidateAndThrowAsync(req, ct);
        return Ok(await _events.UpdateAsync(id, User.GetUserId(), User.GetUserRole(), req, ct));
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        await _events.PublishAsync(id, User.GetUserId(), User.GetUserRole(), ct);
        return Ok(new { id, status = "Published" });
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelEventRequest? req, CancellationToken ct)
    {
        await _events.CancelAsync(id, User.GetUserId(), User.GetUserRole(), req?.Reason, ct);
        return Ok(new { id, status = "Cancelled" });
    }

    [Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _events.DeleteAsync(id, User.GetUserId(), User.GetUserRole(), ct);
        return NoContent();
    }
}
