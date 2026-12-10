using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IAuditLogRepository
{
    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int take = 100, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLog>> GetByCorrelationIdAsync(string correlationId, CancellationToken ct = default);
    Task AddAsync(AuditLog auditLog, CancellationToken ct = default);
}
