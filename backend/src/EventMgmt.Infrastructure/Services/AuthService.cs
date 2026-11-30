using System.Security.Claims;
using EventMgmt.Application.DTOs;
using EventMgmt.Application.Interfaces;
using EventMgmt.Domain.Entities;
using EventMgmt.Domain.Enums;
using EventMgmt.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventMgmt.Infrastructure.Services;

public class AuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppDbContext _db;
    private readonly IJwtTokenService _jwt;

    public AuthService(UserManager<ApplicationUser> userManager, IAppDbContext db, IJwtTokenService jwt)
    {
        _userManager = userManager;
        _db = db;
        _jwt = jwt;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var existing = await _userManager.FindByEmailAsync(req.Email.Trim());
        if (existing != null)
            throw new ConflictException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            FullName = req.FullName.Trim(),
            Email = req.Email.Trim(),
            UserName = req.Email.Trim(),
            PhoneNumber = req.PhoneNumber?.Trim(),
            Department = req.Department?.Trim(),
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, UserRoles.Participant);
        return ToUserDto(user, UserRoles.Participant);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(req.Email.Trim())
            ?? throw new UnauthorizedException("Invalid email or password.");

        if (!user.IsActive)
            throw new UnauthorizedException("Your account has been deactivated. Contact Super Admin.");

        var valid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!valid)
            throw new UnauthorizedException("Invalid email or password.");

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? UserRoles.Participant;

        var (accessToken, expiresAt) = _jwt.GenerateAccessToken(user, role);
        var refreshTokenStr = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenStr,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        return new AuthResponseDto(accessToken, refreshTokenStr, expiresAt, ToUserDto(user, role));
    }

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenRequest req, CancellationToken ct = default)
    {
        var principal = _jwt.GetPrincipalFromExpiredToken(req.AccessToken)
            ?? throw new UnauthorizedException("Invalid access token.");

        var userIdStr = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var userId))
            throw new UnauthorizedException("Invalid token claims.");

        var storedToken = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == req.RefreshToken && t.UserId == userId, ct);

        if (storedToken == null || !storedToken.IsActive)
            throw new UnauthorizedException("Invalid or expired refresh token.");

        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new UnauthorizedException("User not found.");

        if (!user.IsActive)
            throw new UnauthorizedException("User account is inactive.");

        storedToken.RevokedAt = DateTime.UtcNow;

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? UserRoles.Participant;
        var (newAccess, expiresAt) = _jwt.GenerateAccessToken(user, role);
        var newRefresh = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = newRefresh,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);

        return new AuthResponseDto(newAccess, newRefresh, expiresAt, ToUserDto(user, role));
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken, ct);
        if (token != null && token.RevokedAt == null)
        {
            token.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null) return null;
        return await _userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req)
    {
        var user = await _userManager.FindByEmailAsync(req.Email.Trim())
            ?? throw new BadRequestException("Invalid password reset request.");

        var result = await _userManager.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    public async Task<UserDto> GetProfileAsync(Guid userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");
        var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? UserRoles.Participant;
        return ToUserDto(user, role);
    }

    public async Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest req)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        user.FullName = req.FullName.Trim();
        user.PhoneNumber = req.PhoneNumber?.Trim();
        user.Department = req.Department?.Trim();

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BadRequestException(string.Join(" ", result.Errors.Select(e => e.Description)));

        var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? UserRoles.Participant;
        return ToUserDto(user, role);
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(string? search, string? role, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _userManager.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        var allUsers = await query.OrderByDescending(u => u.CreatedAt).ToListAsync(ct);
        var mapped = new List<UserDto>();
        foreach (var u in allUsers)
        {
            var uRole = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? UserRoles.Participant;
            if (!string.IsNullOrWhiteSpace(role) && !string.Equals(uRole, role, StringComparison.OrdinalIgnoreCase))
                continue;
            mapped.Add(ToUserDto(u, uRole));
        }

        var total = mapped.Count;
        var paged = mapped.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<UserDto>(paged, total, page, pageSize);
    }

    public async Task<UserDto> CreateAdminUserAsync(CreateAdminUserRequest req)
    {
        if (!UserRoles.All.Contains(req.Role))
            throw new BadRequestException($"Invalid role '{req.Role}'.");

        var existing = await _userManager.FindByEmailAsync(req.Email.Trim());
        if (existing != null)
            throw new ConflictException("Email already exists.");

        var user = new ApplicationUser
        {
            FullName = req.FullName.Trim(),
            Email = req.Email.Trim(),
            UserName = req.Email.Trim(),
            Department = req.Department?.Trim(),
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var res = await _userManager.CreateAsync(user, req.Password);
        if (!res.Succeeded)
            throw new BadRequestException(string.Join(" ", res.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, req.Role);
        return ToUserDto(user, req.Role);
    }

    public async Task<UserDto> UpdateUserRoleAsync(Guid userId, string newRole)
    {
        if (!UserRoles.All.Contains(newRole))
            throw new BadRequestException($"Invalid role '{newRole}'.");

        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);

        return ToUserDto(user, newRole);
    }

    public async Task<UserDto> UpdateUserStatusAsync(Guid userId, Guid currentAdminId, bool isActive)
    {
        if (userId == currentAdminId && !isActive)
            throw new BadRequestException("You cannot deactivate your own account.");

        var user = await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("User not found.");

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);

        var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? UserRoles.Participant;
        return ToUserDto(user, role);
    }

    public async Task<IReadOnlyList<AppSettingDto>> GetSettingsAsync(CancellationToken ct = default)
    {
        return await _db.AppSettings
            .AsNoTracking()
            .OrderBy(s => s.Key)
            .Select(s => new AppSettingDto(s.Key, s.Value, s.Description, s.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AppSettingDto>> UpdateSettingsAsync(IEnumerable<UpdateAppSettingRequest> updates, CancellationToken ct = default)
    {
        foreach (var item in updates)
        {
            var setting = await _db.AppSettings.FirstOrDefaultAsync(s => s.Key == item.Key, ct);
            if (setting != null)
            {
                setting.Value = item.Value;
                setting.UpdatedAt = DateTime.UtcNow;
            }
        }
        await _db.SaveChangesAsync(ct);
        return await GetSettingsAsync(ct);
    }

    private static UserDto ToUserDto(ApplicationUser u, string role) =>
        new(u.Id, u.FullName, u.Email ?? string.Empty, u.PhoneNumber, u.Department, role, u.IsActive, u.CreatedAt);
}
