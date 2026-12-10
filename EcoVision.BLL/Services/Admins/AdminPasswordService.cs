using EcoVision.BLL.DTOs.Admins;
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

namespace EcoVision.BLL.Services.Admins;

public class AdminPasswordService : IAdminPasswordService
{
    private readonly IUserRepository _users;
    private readonly IAuthTokenRepository _authTokens;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IResetTokenService _tokens;
    private readonly IEmailSender _email;
    private readonly PasswordResetSettings _resetSettings;
    private readonly IValidator<AdminForgotPasswordDto> _forgotValidator;
    private readonly IValidator<AdminResetPasswordDto> _resetValidator;

    public AdminPasswordService(
        IUserRepository users, IAuthTokenRepository authTokens,
        IUnitOfWork uow, IPasswordService passwords, IResetTokenService tokens,
        IEmailSender email, IOptions<PasswordResetSettings> resetSettings,
        IValidator<AdminForgotPasswordDto> forgotValidator,
        IValidator<AdminResetPasswordDto> resetValidator)
    {
        _users = users; _authTokens = authTokens; _uow = uow;
        _passwords = passwords; _tokens = tokens; _email = email;
        _resetSettings = resetSettings.Value;
        _forgotValidator = forgotValidator; _resetValidator = resetValidator;
    }

    public async Task ForgotPasswordAsync(AdminForgotPasswordDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email) };
        await _forgotValidator.ValidateAndThrowAsync(dto, ct);

        var admin = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.Admin, ct);

        // Silent return so the endpoint never reveals whether an email exists
        if (admin is null || !admin.IsActive || admin.DeletedAt is not null) return;

        var now = DateTime.UtcNow;
        await _authTokens.RevokeAllByTypeAsync(admin.UserId, AuthTokenTypes.PasswordReset, now, ct);

        var (token, hash) = _tokens.Create();
        await _authTokens.AddAsync(new AuthToken
        {
            UserId = admin.UserId,
            TokenType = AuthTokenTypes.PasswordReset,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(_resetSettings.TokenExpiryMinutes),
            IsRevoked = false
        }, ct);

        await _uow.SaveChangesAsync(ct);

        var link = $"{_resetSettings.AdminFrontendUrl}?email={Uri.EscapeDataString(admin.Email)}&token={token}";
        await _email.SendPasswordResetAsync(admin.Email, admin.FullName, link, ct);
    }

    public async Task ResetPasswordAsync(AdminResetPasswordDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email), Token = (dto.Token ?? "").Trim() };
        await _resetValidator.ValidateAndThrowAsync(dto, ct);

        var admin = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.Admin, ct);
        var now = DateTime.UtcNow;

        AuthToken? resetToken = null;
        if (admin is { IsActive: true, DeletedAt: null })
        {
            resetToken = await _authTokens.GetLatestActiveByUserAndTypeAsync(
                admin.UserId, AuthTokenTypes.PasswordReset, ct);
        }

        var valid = admin is { IsActive: true, DeletedAt: null }
                    && resetToken is { IsRevoked: false }
                    && resetToken.ExpiresAt > now
                    && _tokens.Matches(dto.Token, resetToken.TokenHash);

        if (!valid) throw new InvalidResetTokenException();

        admin!.PasswordHash = _passwords.Hash(dto.NewPassword);
        resetToken!.IsRevoked = true;
        resetToken.RevokedAt = now;

        // Log the admin out everywhere after a password change
        admin.SecurityStamp = StampGenerator.New();
        await _authTokens.RevokeAllByTypeAsync(admin.UserId, AuthTokenTypes.Refresh, now, ct);

        await _uow.SaveChangesAsync(ct);
    }
}
