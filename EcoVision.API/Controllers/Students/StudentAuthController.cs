using System.Security.Claims;
using EcoVision.API.DTOs.Common;
using EcoVision.API.DTOs.Students;
using EcoVision.BLL.DTOs.Common;
using EcoVision.BLL.DTOs.Students;
using EcoVision.BLL.Interfaces;
using EcoVision.Models.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EcoVision.API.Controllers.Students;

// Controllers stay thin: map the request to a BLL DTO, call a service, map the result back.
// All the real logic lives in the services.
[ApiController]
[Route("api/student/auth")]
public class StudentAuthController : ControllerBase
{
    private readonly IStudentRegistrationService _registration;
    private readonly IStudentAuthService _auth;
    private readonly IStudentPasswordService _password;

    public StudentAuthController(IStudentRegistrationService registration,
        IStudentAuthService auth, IStudentPasswordService password)
    { _registration = registration; _auth = auth; _password = password; }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(StudentRegisterRequest r, CancellationToken ct)
    {
        await _registration.RegisterAsync(new StudentRegisterDto(r.Name, r.Email, r.Password, r.ConfirmPassword), ct);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(StudentLoginRequest r, CancellationToken ct)
        => Ok(ToResponse(await _auth.LoginAsync(new StudentLoginDto(r.Email, r.Password), ct)));

    [HttpPost("refresh")]
    [EnableRateLimiting("token")]
    public async Task<ActionResult<AuthResponse>> Refresh(StudentRefreshTokenRequest r, CancellationToken ct)
        => Ok(ToResponse(await _auth.RefreshAsync(new StudentRefreshTokenDto(r.RefreshToken), ct)));

    [HttpPost("logout")]
    [EnableRateLimiting("token")]
    public async Task<IActionResult> Logout(StudentRefreshTokenRequest r, CancellationToken ct)
    {
        await _auth.LogoutAsync(new StudentRefreshTokenDto(r.RefreshToken), ct);
        return NoContent();
    }

    // Ends every session for the current student, on every device
    [Authorize(Roles = RoleNames.User)]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        await _auth.LogoutAllAsync(id, ct);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(StudentForgotPasswordRequest r, CancellationToken ct)
    {
        await _password.ForgotPasswordAsync(new StudentForgotPasswordDto(r.Email), ct);

        // Same response whether or not the email exists
        return Ok(new { message = "If the email is registered, a reset link has been sent." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(StudentResetPasswordRequest r, CancellationToken ct)
    {
        await _password.ResetPasswordAsync(
            new StudentResetPasswordDto(r.Email, r.Token, r.NewPassword, r.ConfirmNewPassword), ct);
        return Ok(new { message = "Password has been reset successfully." });
    }

    // Handy for checking that a token works and the role check is enforced
    [Authorize(Roles = RoleNames.User)]
    [HttpGet("ping")]
    public IActionResult Ping() => Ok("Hello student");

    private static AuthResponse ToResponse(AuthResultDto x) =>
        new(x.AccessToken, x.AccessTokenExpiresAtUtc, x.RefreshToken, x.RefreshTokenExpiresAtUtc, x.Name, x.Role);
}