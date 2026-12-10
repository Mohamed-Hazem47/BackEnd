using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly EcoVisionDbContext _context;

    public AuditLogRepository(EcoVisionDbContext context) => _context = context;

    public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(int take = 100, CancellationToken ct = default)
        => await _context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.LoggedAt)
            .Take(take)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AuditLog>> GetByCorrelationIdAsync(
        string correlationId, CancellationToken ct = default)
        => await _context.AuditLogs
            .AsNoTracking()
            .Where(a => a.CorrelationId == correlationId)
            .OrderByDescending(a => a.LoggedAt)
            .ToListAsync(ct);

    public async Task AddAsync(AuditLog auditLog, CancellationToken ct = default)
        => await _context.AuditLogs.AddAsync(auditLog, ct);
}
