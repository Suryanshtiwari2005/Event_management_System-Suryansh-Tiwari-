using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using EventMgmt.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Authorize(Roles = $"{UserRoles.EventOrganiser},{UserRoles.SuperAdmin}")]
[Route("api/v1/reports")]
public class ReportsController : ControllerBase
{
    private readonly ReportService _reports;

    public ReportsController(ReportService reports) => _reports = reports;

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboard(CancellationToken ct)
    {
        return Ok(await _reports.GetDashboardStatsAsync(User.GetUserId(), User.GetUserRole(), ct));
    }

    [HttpGet("attendance")]
    public async Task<ActionResult<IReadOnlyList<AttendanceReportRowDto>>> GetAttendance([FromQuery] int? categoryId, CancellationToken ct)
    {
        return Ok(await _reports.GetAttendanceReportAsync(User.GetUserId(), User.GetUserRole(), categoryId, ct));
    }
}
