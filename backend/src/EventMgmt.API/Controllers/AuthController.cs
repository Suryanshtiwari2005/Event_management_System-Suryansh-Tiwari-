using EventMgmt.API.Extensions;
using EventMgmt.Application.DTOs;
using EventMgmt.Infrastructure.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IWebHostEnvironment _env;

    public AuthController(AuthService auth, IValidator<RegisterRequest> registerValidator, IWebHostEnvironment env)
    {
        _auth = auth;
        _registerValidator = registerValidator;
        _env = env;
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest req, CancellationToken ct)
    {
        await _registerValidator.ValidateAndThrowAsync(req, ct);
        var user = await _auth.RegisterAsync(req, ct);
        return Created($"/api/v1/profile", user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequest req, CancellationToken ct)
    {
        var res = await _auth.LoginAsync(req, ct);
        return Ok(res);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshTokenRequest req, CancellationToken ct)
    {
        var res = await _auth.RefreshAsync(req, ct);
        return Ok(res);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest req, CancellationToken ct)
    {
        await _auth.LogoutAsync(req.RefreshToken, ct);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest req)
    {
        var token = await _auth.GeneratePasswordResetTokenAsync(req.Email);
        return Ok(new
        {
            message = "If an account exists for that email, a password reset token has been generated.",
            resetToken = _env.IsDevelopment() ? token : token // Returned for Capstone demo convenience
        });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest req)
    {
        await _auth.ResetPasswordAsync(req);
        return Ok(new { message = "Password has been reset successfully." });
    }
}

[ApiController]
[Authorize]
[Route("api/v1/profile")]
public class ProfileController : ControllerBase
{
    private readonly AuthService _auth;

    public ProfileController(AuthService auth) => _auth = auth;

    [HttpGet]
    public async Task<ActionResult<UserDto>> GetProfile()
    {
        return Ok(await _auth.GetProfileAsync(User.GetUserId()));
    }

    [HttpPut]
    public async Task<ActionResult<UserDto>> UpdateProfile(UpdateProfileRequest req)
    {
        return Ok(await _auth.UpdateProfileAsync(User.GetUserId(), req));
    }
}
