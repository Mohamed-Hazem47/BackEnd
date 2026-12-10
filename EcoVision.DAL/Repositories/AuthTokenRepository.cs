using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class AuthTokenRepository : IAuthTokenRepository
{
    private readonly EcoVisionDbContext _context;

    public AuthTokenRepository(EcoVisionDbContext context) => _context = context;

    public Task<AuthToken?> GetByHashAsync(string tokenHash, string tokenType, CancellationToken ct = default)
        => _context.AuthTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.TokenType == tokenType, ct);

    public Task<AuthToken?> GetLatestActiveByUserAndTypeAsync(
        Guid userId, string tokenType, CancellationToken ct = default)
        => _context.AuthTokens
            .Where(t => t.UserId == userId && t.TokenType == tokenType && !t.IsRevoked)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(AuthToken token, CancellationToken ct = default)
        => await _context.AuthTokens.AddAsync(token, ct);

    public async Task RevokeAllByTypeAsync(
        Guid userId, string tokenType, DateTime revokedAtUtc, CancellationToken ct = default)
    {
        var activeTokens = await _context.AuthTokens
            .Where(t => t.UserId == userId && t.TokenType == tokenType && !t.IsRevoked)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.IsRevoked = true;
            token.RevokedAt = revokedAtUtc;
        }
    }
}
