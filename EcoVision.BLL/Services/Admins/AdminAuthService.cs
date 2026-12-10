using EcoVision.BLL.DTOs.Admins;
using EcoVision.BLL.DTOs.Common;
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

// Mirrors StudentAuthService for Admin role accounts.
public class AdminAuthService : IAdminAuthService
{
    private readonly IUserRepository _users;
    private readonly IAuthTokenRepository _authTokens;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IRefreshTokenService _refreshService;
    private readonly JwtSettings _jwtSettings;
    private readonly IValidator<AdminLoginDto> _loginValidator;
    private readonly IValidator<AdminRefreshTokenDto> _refreshValidator;

    public AdminAuthService(
        IUserRepository users, IAuthTokenRepository authTokens,
        IUnitOfWork uow, IPasswordService passwords, IJwtTokenGenerator jwt,
        IRefreshTokenService refreshService, IOptions<JwtSettings> jwtSettings,
        IValidator<AdminLoginDto> loginValidator,
        IValidator<AdminRefreshTokenDto> refreshValidator)
    {
        _users = users; _authTokens = authTokens; _uow = uow;
        _passwords = passwords; _jwt = jwt; _refreshService = refreshService;
        _jwtSettings = jwtSettings.Value;
        _loginValidator = loginValidator; _refreshValidator = refreshValidator;
    }

    public async Task<AuthResultDto> LoginAsync(AdminLoginDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email) };
        await _loginValidator.ValidateAndThrowAsync(dto, ct);

        var admin = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.Admin, ct);
        var passwordOk = _passwords.Verify(dto.Password, admin?.PasswordHash);

        if (admin is null || !admin.IsActive || admin.DeletedAt is not null || !passwordOk)
            throw new InvalidCredentialsException();

        admin.LastLoginAt = DateTime.UtcNow;
        var result = await IssueTokensAsync(admin, ct);
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    public async Task<AuthResultDto> RefreshAsync(AdminRefreshTokenDto dto, CancellationToken ct = default)
    {
        dto = dto with { RefreshToken = (dto.RefreshToken ?? "").Trim() };
        await _refreshValidator.ValidateAndThrowAsync(dto, ct);

        var stored = await _authTokens.GetByHashAsync(
            _refreshService.Hash(dto.RefreshToken), AuthTokenTypes.Refresh, ct);
        if (stored is null || stored.User.Role != RoleNames.Admin)
            throw new InvalidRefreshTokenException();

        var admin = stored.User;
        var now = DateTime.UtcNow;

        // Reuse of a revoked token: assume theft and end every session for this admin
        if (stored.IsRevoked || stored.RevokedAt is not null)
        {
            admin.SecurityStamp = StampGenerator.New();
            await _authTokens.RevokeAllByTypeAsync(admin.UserId, AuthTokenTypes.Refresh, now, ct);
            await _uow.SaveChangesAsync(ct);
            throw new InvalidRefreshTokenException();
        }

        if (stored.ExpiresAt <= now || !admin.IsActive || admin.DeletedAt is not null)
            throw new InvalidRefreshTokenException();

        // Rotation: retire the old token and hand out a fresh pair
        stored.IsRevoked = true;
        stored.RevokedAt = now;
        var result = await IssueTokensAsync(admin, ct);
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    public async Task LogoutAsync(AdminRefreshTokenDto dto, CancellationToken ct = default)
    {
        dto = dto with { RefreshToken = (dto.RefreshToken ?? "").Trim() };
        await _refreshValidator.ValidateAndThrowAsync(dto, ct);

        var stored = await _authTokens.GetByHashAsync(
            _refreshService.Hash(dto.RefreshToken), AuthTokenTypes.Refresh, ct);
        if (stored is null || stored.User.Role != RoleNames.Admin || stored.IsRevoked) return;

        stored.IsRevoked = true;
        stored.RevokedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }

    public async Task LogoutAllAsync(Guid adminId, CancellationToken ct = default)
    {
        var admin = await _users.GetByIdAsync(adminId, ct);
        if (admin is null || admin.Role != RoleNames.Admin) return;

        admin.SecurityStamp = StampGenerator.New();
        await _authTokens.RevokeAllByTypeAsync(admin.UserId, AuthTokenTypes.Refresh, DateTime.UtcNow, ct);
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<AuthResultDto> IssueTokensAsync(User admin, CancellationToken ct)
    {
        var access = _jwt.Generate(admin.UserId, admin.FullName, admin.Email,
                                   RoleNames.Admin, admin.SecurityStamp);

        var (token, hash) = _refreshService.Create();
        var now = DateTime.UtcNow;
        var expires = now.AddDays(_jwtSettings.RefreshTokenExpiryDays);

        await _authTokens.AddAsync(new AuthToken
        {
            UserId = admin.UserId,
            TokenType = AuthTokenTypes.Refresh,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = expires,
            IsRevoked = false
        }, ct);

        return new AuthResultDto(access.Token, access.ExpiresAtUtc, token, expires,
                                 admin.FullName, RoleNames.Admin);
    }
}
