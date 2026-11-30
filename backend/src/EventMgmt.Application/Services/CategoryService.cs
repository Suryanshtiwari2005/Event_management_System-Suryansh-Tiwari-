using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Application.Services;

public class CategoryService
{
    private readonly IAppDbContext _db;

    public CategoryService(IAppDbContext db) => _db = db;

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(bool includeInactive = false, CancellationToken ct = default)
    {
        var query = _db.Categories.AsNoTracking();
        if (!includeInactive)
            query = query.Where(c => c.IsActive);

        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Description, c.IsActive))
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest req, CancellationToken ct = default)
    {
        var exists = await _db.Categories.AnyAsync(c => c.Name.ToLower() == req.Name.Trim().ToLower(), ct);
        if (exists)
            throw new ConflictException($"Category '{req.Name}' already exists.");

        var category = new Category
        {
            Name = req.Name.Trim(),
            Description = req.Description?.Trim(),
            IsActive = true
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Description, category.IsActive);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest req, CancellationToken ct = default)
    {
        var category = await _db.Categories.FindAsync(new object[] { id }, ct)
            ?? throw new NotFoundException("Category not found.");

        var duplicate = await _db.Categories.AnyAsync(
            c => c.Id != id && c.Name.ToLower() == req.Name.Trim().ToLower(), ct);
        if (duplicate)
            throw new ConflictException($"Category '{req.Name}' already exists.");

        category.Name = req.Name.Trim();
        category.Description = req.Description?.Trim();
        category.IsActive = req.IsActive;

        await _db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name, category.Description, category.IsActive);
    }
}
