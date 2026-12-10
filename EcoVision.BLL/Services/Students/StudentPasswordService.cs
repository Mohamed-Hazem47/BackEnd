using EcoVision.BLL.DTOs.Students;
using EcoVision.BLL.Exceptions;
using EcoVision.BLL.Interfaces;
using EcoVision.BLL.Services.Common;
using EcoVision.BLL.Settings;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.DAL.UnitOfWorks;
using EcoVision.Models.Constants;
using EcoVision.Models.Entities;
using FluentValidation;
using Microsoft.Extensions.Options;
using static EcoVision.BLL.Validators.Common.ValidatorExtensions;

namespace EcoVision.BLL.Services.Students;

public class StudentPasswordService : IStudentPasswordService
{
    private readonly IUserRepository _users;
    private readonly IAuthTokenRepository _authTokens;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IResetTokenService _tokens;
    private readonly IEmailSender _email;
    private readonly PasswordResetSettings _resetSettings;
    private readonly IValidator<StudentForgotPasswordDto> _forgotValidator;
    private readonly IValidator<StudentResetPasswordDto> _resetValidator;

    public StudentPasswordService(
        IUserRepository users, IAuthTokenRepository authTokens,
        IUnitOfWork uow, IPasswordService passwords, IResetTokenService tokens,
        IEmailSender email, IOptions<PasswordResetSettings> resetSettings,
        IValidator<StudentForgotPasswordDto> forgotValidator,
        IValidator<StudentResetPasswordDto> resetValidator)
    {
        _users = users; _authTokens = authTokens; _uow = uow;
        _passwords = passwords; _tokens = tokens; _email = email;
        _resetSettings = resetSettings.Value;
        _forgotValidator = forgotValidator; _resetValidator = resetValidator;
    }

    public async Task ForgotPasswordAsync(StudentForgotPasswordDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email) };
        await _forgotValidator.ValidateAndThrowAsync(dto, ct);

        var user = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.User, ct);

        // Return silently if there's no such user. The controller answers the same way
        // either way, so nobody can use this endpoint to find out who is registered.
        if (user is null || !user.IsActive || user.DeletedAt is not null) return;

        var now = DateTime.UtcNow;
        await _authTokens.RevokeAllByTypeAsync(user.UserId, AuthTokenTypes.PasswordReset, now, ct);

        var (token, hash) = _tokens.Create();
        await _authTokens.AddAsync(new AuthToken
        {
            UserId = user.UserId,
            TokenType = AuthTokenTypes.PasswordReset,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(_resetSettings.TokenExpiryMinutes),
            IsRevoked = false
        }, ct);

        await _uow.SaveChangesAsync(ct);

        var link = $"{_resetSettings.StudentFrontendUrl}?email={Uri.EscapeDataString(user.Email)}&token={token}";
        await _email.SendPasswordResetAsync(user.Email, user.FullName, link, ct);
    }

    public async Task ResetPasswordAsync(StudentResetPasswordDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email), Token = (dto.Token ?? "").Trim() };
        await _resetValidator.ValidateAndThrowAsync(dto, ct);

        var user = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.User, ct);
        var now = DateTime.UtcNow;

        AuthToken? resetToken = null;
        if (user is { IsActive: true, DeletedAt: null })
        {
            resetToken = await _authTokens.GetLatestActiveByUserAndTypeAsync(
                user.UserId, AuthTokenTypes.PasswordReset, ct);
        }

        var valid = user is { IsActive: true, DeletedAt: null }
                    && resetToken is { IsRevoked: false }
                    && resetToken.ExpiresAt > now
                    && _tokens.Matches(dto.Token, resetToken.TokenHash);

        // Same error whether the email is unknown, the token is wrong, or it has expired
        if (!valid) throw new InvalidResetTokenException();

        user!.PasswordHash = _passwords.Hash(dto.NewPassword);

        // Reset tokens are single-use
        resetToken!.IsRevoked = true;
        resetToken.RevokedAt = now;

        // After a password change, every existing session should stop working
        user.SecurityStamp = StampGenerator.New();
        await _authTokens.RevokeAllByTypeAsync(user.UserId, AuthTokenTypes.Refresh, now, ct);

        await _uow.SaveChangesAsync(ct);
    }
}
