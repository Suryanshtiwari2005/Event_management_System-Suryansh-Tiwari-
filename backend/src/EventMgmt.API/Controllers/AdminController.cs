using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Domain.Enums;
using EventMgmt.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoles.SuperAdmin)]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly AuthService _auth;

    public AdminController(AuthService auth) => _auth = auth;

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<UserDto>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await _auth.GetUsersAsync(search, role, page, pageSize, ct));
    }

    [HttpPost("users")]
    public async Task<ActionResult<UserDto>> CreateUser(CreateAdminUserRequest req)
    {
        var user = await _auth.CreateAdminUserAsync(req);
        return Created($"/api/v1/admin/users/{user.Id}", user);
    }

    [HttpPut("users/{id:guid}/role")]
    public async Task<ActionResult<UserDto>> UpdateRole(Guid id, UpdateUserRoleRequest req)
    {
        return Ok(await _auth.UpdateUserRoleAsync(id, req.Role));
    }

    [HttpPatch("users/{id:guid}/status")]
    public async Task<ActionResult<UserDto>> UpdateStatus(Guid id, UpdateUserStatusRequest req)
    {
        return Ok(await _auth.UpdateUserStatusAsync(id, User.GetUserId(), req.IsActive));
    }

    [HttpGet("settings")]
    public async Task<ActionResult<IReadOnlyList<AppSettingDto>>> GetSettings(CancellationToken ct)
    {
        return Ok(await _auth.GetSettingsAsync(ct));
    }

    [HttpPut("settings")]
    public async Task<ActionResult<IReadOnlyList<AppSettingDto>>> UpdateSettings(
        List<UpdateAppSettingRequest> updates,
        CancellationToken ct)
    {
        return Ok(await _auth.UpdateSettingsAsync(updates, ct));
    }
}
