using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IAuthTokenRepository
{
    Task<AuthToken?> GetByHashAsync(string tokenHash, string tokenType, CancellationToken ct = default);
    Task<AuthToken?> GetLatestActiveByUserAndTypeAsync(Guid userId, string tokenType, CancellationToken ct = default);
    Task AddAsync(AuthToken token, CancellationToken ct = default);
    Task RevokeAllByTypeAsync(Guid userId, string tokenType, DateTime revokedAtUtc, CancellationToken ct = default);
}
