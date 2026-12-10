using EcoVision.BLL.DTOs.Students;
using EcoVision.BLL.Exceptions;
using EcoVision.BLL.Services.Common;
using EcoVision.BLL.Services.Students;
using EcoVision.BLL.Settings;
using EcoVision.BLL.Tests.Fakes;
using EcoVision.BLL.Validators.Students;
using EcoVision.Models.Constants;
using EcoVision.Models.Entities;
using Microsoft.Extensions.Options;

namespace EcoVision.BLL.Tests.Services;

public class StudentAuthAndPasswordServiceTests
{
    private static JwtSettings CreateJwtSettings() => new()
    {
        Key = "super-secret-testing-signing-key-32-chars",
        Issuer = "EcoVision",
        Audience = "EcoVision.Clients",
        ExpiryMinutes = 15,
        RefreshTokenExpiryDays = 7
    };

    private static PasswordResetSettings CreateResetSettings() => new()
    {
        StudentFrontendUrl = "https://localhost:3000/student/reset-password",
        AdminFrontendUrl = "https://localhost:3000/admin/reset-password",
        TokenExpiryMinutes = 30
    };

    [Fact]
    public async Task LoginAsync_SucceedsAndStoresHashedRefreshToken()
    {
        var users = new FakeUserRepository();
        var authTokens = new FakeAuthTokenRepository();
        var uow = new FakeUnitOfWork();
        var passwords = new FakePasswordService();
        var jwtSettings = CreateJwtSettings();

        users.Users.Add(new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Ahmed Hassan",
            Email = "ahmed@example.com",
            PasswordHash = passwords.Hash("Strong123"),
            Role = RoleNames.User,
            IsActive = true
        });

        var refreshService = new RefreshTokenService();
        var authService = new StudentAuthService(
            users,
            authTokens,
            uow,
            passwords,
            new JwtTokenGenerator(Options.Create(jwtSettings)),
            refreshService,
            Options.Create(jwtSettings),
            new StudentLoginDtoValidator(),
            new StudentRefreshTokenDtoValidator());

        var result = await authService.LoginAsync(new StudentLoginDto("  AHMED@example.com ", "Strong123"));

        Assert.Equal("Ahmed Hassan", result.Name);
        Assert.Equal(RoleNames.User, result.Role);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));

        var stored = Assert.Single(authTokens.Tokens);
        Assert.Equal(AuthTokenTypes.Refresh, stored.TokenType);
        Assert.Equal(refreshService.Hash(result.RefreshToken), stored.TokenHash);
        Assert.Equal(1, uow.SaveChangesCallCount);
    }

    [Fact]
    public async Task LoginAsync_ThrowsInvalidCredentialsForInactiveUser()
    {
        var users = new FakeUserRepository();
        var passwords = new FakePasswordService();

        users.Users.Add(new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Ahmed Hassan",
            Email = "ahmed@example.com",
            PasswordHash = passwords.Hash("Strong123"),
            Role = RoleNames.User,
            IsActive = false
        });

        var jwtSettings = CreateJwtSettings();
        var authService = new StudentAuthService(
            users,
            new FakeAuthTokenRepository(),
            new FakeUnitOfWork(),
            passwords,
            new JwtTokenGenerator(Options.Create(jwtSettings)),
            new RefreshTokenService(),
            Options.Create(jwtSettings),
            new StudentLoginDtoValidator(),
            new StudentRefreshTokenDtoValidator());

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            authService.LoginAsync(new StudentLoginDto("ahmed@example.com", "Strong123")));
    }

    [Fact]
    public async Task RefreshAsync_RevokesAllAndRotatesStampWhenRevokedTokenReused()
    {
        var users = new FakeUserRepository();
        var authTokens = new FakeAuthTokenRepository();
        var uow = new FakeUnitOfWork();
        var refreshService = new RefreshTokenService();
        var jwtSettings = CreateJwtSettings();

        var user = new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Ahmed Hassan",
            Email = "ahmed@example.com",
            PasswordHash = "hashed::Strong123",
            Role = RoleNames.User,
            SecurityStamp = "original-stamp",
            IsActive = true
        };
        users.Users.Add(user);

        var (reusedRaw, reusedHash) = refreshService.Create();
        var (_, activeHash) = refreshService.Create();

        authTokens.Tokens.Add(new AuthToken
        {
            TokenId = 1,
            UserId = user.UserId,
            User = user,
            TokenType = AuthTokenTypes.Refresh,
            TokenHash = reusedHash,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = true,
            RevokedAt = DateTime.UtcNow.AddMinutes(-5)
        });
        authTokens.Tokens.Add(new AuthToken
        {
            TokenId = 2,
            UserId = user.UserId,
            User = user,
            TokenType = AuthTokenTypes.Refresh,
            TokenHash = activeHash,
            CreatedAt = DateTime.UtcNow.AddMinutes(-4),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false,
            RevokedAt = null
        });

        var authService = new StudentAuthService(
            users,
            authTokens,
            uow,
            new FakePasswordService(),
            new JwtTokenGenerator(Options.Create(jwtSettings)),
            refreshService,
            Options.Create(jwtSettings),
            new StudentLoginDtoValidator(),
            new StudentRefreshTokenDtoValidator());

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            authService.RefreshAsync(new StudentRefreshTokenDto(reusedRaw)));

        Assert.NotEqual("original-stamp", user.SecurityStamp);
        Assert.All(authTokens.Tokens, t =>
        {
            Assert.True(t.IsRevoked);
            Assert.NotNull(t.RevokedAt);
        });
        Assert.Equal(1, uow.SaveChangesCallCount);
    }

    [Fact]
    public async Task ForgotAndResetPassword_IssuesTokenAndInvalidatesExistingSessions()
    {
        var users = new FakeUserRepository();
        var authTokens = new FakeAuthTokenRepository();
        var uow = new FakeUnitOfWork();
        var passwords = new FakePasswordService();
        var resetTokens = new ResetTokenService();
        var emailSender = new FakeEmailSender();

        var user = new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Ahmed Hassan",
            Email = "ahmed@example.com",
            PasswordHash = passwords.Hash("OldPass123"),
            Role = RoleNames.User,
            SecurityStamp = "old-stamp",
            IsActive = true
        };
        users.Users.Add(user);

        authTokens.Tokens.Add(new AuthToken
        {
            TokenId = 1,
            UserId = user.UserId,
            User = user,
            TokenType = AuthTokenTypes.Refresh,
            TokenHash = "active-session-hash",
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            IsRevoked = false
        });

        var service = new StudentPasswordService(
            users,
            authTokens,
            uow,
            passwords,
            resetTokens,
            emailSender,
            Options.Create(CreateResetSettings()),
            new StudentForgotPasswordDtoValidator(),
            new StudentResetPasswordDtoValidator());

        await service.ForgotPasswordAsync(new StudentForgotPasswordDto("ahmed@example.com"));

        var sent = Assert.Single(emailSender.SentEmails);
        var token = sent.ResetLink.Split("token=")[1];

        await service.ResetPasswordAsync(new StudentResetPasswordDto(
            "ahmed@example.com",
            token,
            "NewStrong123",
            "NewStrong123"));

        Assert.Equal("hashed::NewStrong123", user.PasswordHash);
        Assert.NotEqual("old-stamp", user.SecurityStamp);
        Assert.All(authTokens.Tokens, t =>
        {
            Assert.True(t.IsRevoked);
            Assert.NotNull(t.RevokedAt);
        });
    }

    [Fact]
    public async Task TokenStampValidator_ValidatesActiveUserAndMatchingStamp()
    {
        var users = new FakeUserRepository();

        var user = new User
        {
            UserId = Guid.NewGuid(),
            FullName = "Ahmed Hassan",
            Email = "ahmed@example.com",
            PasswordHash = "hash",
            Role = RoleNames.User,
            SecurityStamp = "stamp-123",
            IsActive = true
        };
        users.Users.Add(user);

        var validator = new TokenStampValidator(users);

        Assert.True(await validator.IsValidAsync(RoleNames.User, user.UserId.ToString(), "stamp-123"));
        Assert.False(await validator.IsValidAsync(RoleNames.User, user.UserId.ToString(), "wrong-stamp"));
        Assert.False(await validator.IsValidAsync(RoleNames.Admin, user.UserId.ToString(), "stamp-123"));
        Assert.False(await validator.IsValidAsync(RoleNames.User, "not-a-guid", "stamp-123"));
    }
}
