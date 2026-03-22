using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalFinanceTracker.Api.Common;
using PersonalFinanceTracker.Api.Data;
using PersonalFinanceTracker.Api.DTOs.Auth;
using PersonalFinanceTracker.Api.Entities;
using PersonalFinanceTracker.Api.Services;

namespace PersonalFinanceTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext context, IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await context.Users.AnyAsync(x => x.Email == email);
        if (exists)
        {
            return Conflict(new { message = "Email already exists." });
        }

        if (!PasswordValidator.Validate(request.Password, out var error))
        {
            return BadRequest(new { message = error });
        }

        var user = new User
        {
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? null : request.DisplayName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
        };

        SetRefreshToken(user);

        context.Users.Add(user);
        await context.SaveChangesAsync();

        return Ok(BuildAuthResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Email and password are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(x => x.Email == email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        SetRefreshToken(user);
        await context.SaveChangesAsync();

        return Ok(BuildAuthResponse(user));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { message = "Email and refresh token are required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (user is null)
        {
            return Unauthorized(new { message = "Invalid refresh token request." });
        }

        if (user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Refresh token is invalid or expired." });
        }

        SetRefreshToken(user);
        await context.SaveChangesAsync();

        return Ok(BuildAuthResponse(user));
    }

    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(x => x.Email == email);

        if (user is null)
        {
            return Ok(new { message = "If the account exists, a reset token has been generated." });
        }

        user.PasswordResetToken = jwtTokenService.GenerateRefreshToken();
        user.PasswordResetTokenExpiresAt = DateTime.UtcNow.AddMinutes(30);
        await context.SaveChangesAsync();

        return Ok(new
        {
            message = "Reset token generated.",
            resetToken = user.PasswordResetToken
        });
    }

    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.ResetToken))
        {
            return BadRequest(new { message = "Email and reset token are required." });
        }

        if (!PasswordValidator.Validate(request.NewPassword, out var error))
        {
            return BadRequest(new { message = error });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var user = await context.Users.FirstOrDefaultAsync(x => x.Email == email);
        if (user is null)
        {
            return BadRequest(new { message = "Invalid reset request." });
        }

        if (string.IsNullOrWhiteSpace(user.PasswordResetToken) ||
            user.PasswordResetToken != request.ResetToken ||
            user.PasswordResetTokenExpiresAt is null ||
            user.PasswordResetTokenExpiresAt <= DateTime.UtcNow)
        {
            return BadRequest(new { message = "Reset token is invalid or expired." });
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiresAt = null;
        await context.SaveChangesAsync();

        return Ok(new { message = "Password reset successful." });
    }

    private void SetRefreshToken(User user)
    {
        user.RefreshToken = jwtTokenService.GenerateRefreshToken();
        user.RefreshTokenExpiresAt = jwtTokenService.GetRefreshTokenExpiryUtc();
    }

    private AuthResponse BuildAuthResponse(User user)
    {
        var accessToken = jwtTokenService.GenerateAccessToken(user, out var expiresAtUtc);
        return new AuthResponse(
            accessToken,
            user.RefreshToken ?? string.Empty,
            expiresAtUtc,
            new AuthUserDto(user.Id, user.Email, user.DisplayName)
        );
    }
}
