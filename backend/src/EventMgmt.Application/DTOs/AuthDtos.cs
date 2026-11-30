namespace EventMgmt.Application.DTOs;

public record UserDto(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string? Department,
    string Role,
    bool IsActive,
    DateTime CreatedAt
);

public record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string? PhoneNumber,
    string? Department
);

public record LoginRequest(string Email, string Password);

public record RefreshTokenRequest(string AccessToken, string RefreshToken);

public record LogoutRequest(string RefreshToken);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record UpdateProfileRequest(string FullName, string? PhoneNumber, string? Department);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

public record CreateAdminUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    string? Department
);

public record UpdateUserRoleRequest(string Role);

public record UpdateUserStatusRequest(bool IsActive);

public record AppSettingDto(string Key, string Value, string? Description, DateTime UpdatedAt);

public record UpdateAppSettingRequest(string Key, string Value);
