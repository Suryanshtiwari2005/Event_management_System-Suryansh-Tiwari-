using EventMgmt.Application.DTOs;
using EventMgmt.Application.Services;
using EventMgmt.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Route("api/v1/categories")]
public class CategoriesController : ControllerBase
{
    private readonly CategoryService _categories;

    public CategoriesController(CategoryService categories) => _categories = categories;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll([FromQuery] bool includeInactive = false, CancellationToken ct = default)
    {
        return Ok(await _categories.GetAllAsync(includeInactive, ct));
    }

    [Authorize(Roles = UserRoles.SuperAdmin)]
    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(CreateCategoryRequest req, CancellationToken ct)
    {
        var created = await _categories.CreateAsync(req, ct);
        return Created($"/api/v1/categories/{created.Id}", created);
    }

    [Authorize(Roles = UserRoles.SuperAdmin)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryDto>> Update(int id, UpdateCategoryRequest req, CancellationToken ct)
    {
        return Ok(await _categories.UpdateAsync(id, req, ct));
    }
}
