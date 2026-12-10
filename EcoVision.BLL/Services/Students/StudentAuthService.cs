using EcoVision.BLL.DTOs.Common;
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

// Handles sessions for standard users (Role = "User"): login, refresh, logout.
public class StudentAuthService : IStudentAuthService
{
    private readonly IUserRepository _users;
    private readonly IAuthTokenRepository _authTokens;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordService _passwords;
    private readonly IJwtTokenGenerator _jwt;
    private readonly IRefreshTokenService _refreshService;
    private readonly JwtSettings _jwtSettings;
    private readonly IValidator<StudentLoginDto> _loginValidator;
    private readonly IValidator<StudentRefreshTokenDto> _refreshValidator;

    public StudentAuthService(
        IUserRepository users, IAuthTokenRepository authTokens,
        IUnitOfWork uow, IPasswordService passwords, IJwtTokenGenerator jwt,
        IRefreshTokenService refreshService, IOptions<JwtSettings> jwtSettings,
        IValidator<StudentLoginDto> loginValidator,
        IValidator<StudentRefreshTokenDto> refreshValidator)
    {
        _users = users; _authTokens = authTokens; _uow = uow;
        _passwords = passwords; _jwt = jwt; _refreshService = refreshService;
        _jwtSettings = jwtSettings.Value;
        _loginValidator = loginValidator; _refreshValidator = refreshValidator;
    }

    public async Task<AuthResultDto> LoginAsync(StudentLoginDto dto, CancellationToken ct = default)
    {
        dto = dto with { Email = NormalizeEmail(dto.Email) };
        await _loginValidator.ValidateAndThrowAsync(dto, ct);

        var user = await _users.GetByEmailAndRoleAsync(dto.Email, RoleNames.User, ct);

        // Always verify, even when the user is null, to keep response times similar
        var passwordOk = _passwords.Verify(dto.Password, user?.PasswordHash);

        // One generic error for every failure reason, so we don't reveal which part was wrong
        if (user is null || !user.IsActive || user.DeletedAt is not null || !passwordOk)
            throw new InvalidCredentialsException();

        user.LastLoginAt = DateTime.UtcNow;
        var result = await IssueTokensAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    public async Task<AuthResultDto> RefreshAsync(StudentRefreshTokenDto dto, CancellationToken ct = default)
    {
        dto = dto with { RefreshToken = (dto.RefreshToken ?? "").Trim() };
        await _refreshValidator.ValidateAndThrowAsync(dto, ct);

        var stored = await _authTokens.GetByHashAsync(
            _refreshService.Hash(dto.RefreshToken), AuthTokenTypes.Refresh, ct);
        if (stored is null || stored.User.Role != RoleNames.User)
            throw new InvalidRefreshTokenException();

        var user = stored.User;
        var now = DateTime.UtcNow;

        // A revoked token being used again probably means it was stolen.
        // Kill every session for this user, not just this token.
        if (stored.IsRevoked || stored.RevokedAt is not null)
        {
            user.SecurityStamp = StampGenerator.New();
            await _authTokens.RevokeAllByTypeAsync(user.UserId, AuthTokenTypes.Refresh, now, ct);
            await _uow.SaveChangesAsync(ct);
            throw new InvalidRefreshTokenException();
        }

        if (stored.ExpiresAt <= now || !user.IsActive || user.DeletedAt is not null)
            throw new InvalidRefreshTokenException();

        // Rotation: each refresh token works exactly once, then a new pair is issued
        stored.IsRevoked = true;
        stored.RevokedAt = now;
        var result = await IssueTokensAsync(user, ct);
        await _uow.SaveChangesAsync(ct);
        return result;
    }

    public async Task LogoutAsync(StudentRefreshTokenDto dto, CancellationToken ct = default)
    {
        dto = dto with { RefreshToken = (dto.RefreshToken ?? "").Trim() };
        await _refreshValidator.ValidateAndThrowAsync(dto, ct);

        var stored = await _authTokens.GetByHashAsync(
            _refreshService.Hash(dto.RefreshToken), AuthTokenTypes.Refresh, ct);

        // Idempotent: logging out twice (or with an unknown token) is not an error
        if (stored is null || stored.User.Role != RoleNames.User || stored.IsRevoked) return;

        stored.IsRevoked = true;
        stored.RevokedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }

    public async Task LogoutAllAsync(Guid studentId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(studentId, ct);
        if (user is null || user.Role != RoleNames.User) return;

        // New stamp invalidates all existing access tokens immediately,
        // and revoking the refresh tokens stops new ones from being minted.
        user.SecurityStamp = StampGenerator.New();
        await _authTokens.RevokeAllByTypeAsync(user.UserId, AuthTokenTypes.Refresh, DateTime.UtcNow, ct);
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<AuthResultDto> IssueTokensAsync(User user, CancellationToken ct)
    {
        var access = _jwt.Generate(user.UserId, user.FullName, user.Email,
                                   RoleNames.User, user.SecurityStamp);

        var (token, hash) = _refreshService.Create();
        var now = DateTime.UtcNow;
        var expires = now.AddDays(_jwtSettings.RefreshTokenExpiryDays);

        await _authTokens.AddAsync(new AuthToken
        {
            UserId = user.UserId,
            TokenType = AuthTokenTypes.Refresh,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = expires,
            IsRevoked = false
        }, ct);

        return new AuthResultDto(access.Token, access.ExpiresAtUtc, token, expires,
                                 user.FullName, RoleNames.User);
    }
}
