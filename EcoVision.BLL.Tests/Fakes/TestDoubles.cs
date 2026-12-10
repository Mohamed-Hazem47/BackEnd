using EcoVision.BLL.Interfaces;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.DAL.UnitOfWorks;
using EcoVision.Models.Entities;

namespace EcoVision.BLL.Tests.Fakes;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.UserId == userId && u.DeletedAt is null));

    public Task<User?> GetByIdAsNoTrackingAsync(Guid userId, CancellationToken ct = default)
        => GetByIdAsync(userId, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Email == email && u.DeletedAt is null));

    public Task<User?> GetByEmailAndRoleAsync(string email, string role, CancellationToken ct = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Email == email && u.Role == role && u.DeletedAt is null));

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => Task.FromResult(Users.Any(u => u.Email == email));

    public Task AddAsync(User user, CancellationToken ct = default)
    {
        Users.Add(user);
        return Task.CompletedTask;
    }
}

internal sealed class FakeAuthTokenRepository : IAuthTokenRepository
{
    private long _nextId = 1;
    public List<AuthToken> Tokens { get; } = [];

    public Task<AuthToken?> GetByHashAsync(string tokenHash, string tokenType, CancellationToken ct = default)
        => Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash && t.TokenType == tokenType));

    public Task<AuthToken?> GetLatestActiveByUserAndTypeAsync(
        Guid userId, string tokenType, CancellationToken ct = default)
        => Task.FromResult(Tokens
            .Where(t => t.UserId == userId && t.TokenType == tokenType && !t.IsRevoked)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefault());

    public Task AddAsync(AuthToken token, CancellationToken ct = default)
    {
        if (token.TokenId == 0) token.TokenId = _nextId++;
        Tokens.Add(token);
        return Task.CompletedTask;
    }

    public Task RevokeAllByTypeAsync(
        Guid userId, string tokenType, DateTime revokedAtUtc, CancellationToken ct = default)
    {
        foreach (var token in Tokens.Where(t => t.UserId == userId && t.TokenType == tokenType && !t.IsRevoked))
        {
            token.IsRevoked = true;
            token.RevokedAt = revokedAtUtc;
        }

        return Task.CompletedTask;
    }
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        SaveChangesCallCount++;
        return Task.FromResult(1);
    }
}

internal sealed class FakePasswordService : IPasswordService
{
    public string Hash(string password) => $"hashed::{password}";

    public bool Verify(string password, string? passwordHash)
        => passwordHash == $"hashed::{password}";
}

internal sealed class FakeEmailSender : IEmailSender
{
    public List<(string ToEmail, string ToName, string ResetLink)> SentEmails { get; } = [];

    public Task SendPasswordResetAsync(string toEmail, string toName, string resetLink, CancellationToken ct = default)
    {
        SentEmails.Add((toEmail, toName, resetLink));
        return Task.CompletedTask;
    }
}
