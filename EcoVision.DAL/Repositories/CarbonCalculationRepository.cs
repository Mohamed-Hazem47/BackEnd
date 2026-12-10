using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class CarbonCalculationRepository : ICarbonCalculationRepository
{
    private readonly EcoVisionDbContext _context;

    public CarbonCalculationRepository(EcoVisionDbContext context) => _context = context;

    public async Task<IReadOnlyList<CarbonCalculation>> GetByUserRangeAsync(
        Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => await _context.CarbonCalculations
            .AsNoTracking()
            .Where(c => c.UserId == userId && c.CalculatedAt >= fromUtc && c.CalculatedAt <= toUtc)
            .OrderByDescending(c => c.CalculatedAt)
            .Include(c => c.Factor)
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<int, decimal>> GetInstitutionalSummaryByScopeAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var rows = await _context.CarbonCalculations
            .AsNoTracking()
            .Where(c => c.CalculatedAt >= fromUtc && c.CalculatedAt <= toUtc)
            .GroupBy(c => c.Scope)
            .Select(g => new { Scope = g.Key, TotalCo2eKg = g.Sum(x => x.Co2eKg) })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.Scope, r => r.TotalCo2eKg);
    }

    public async Task AddAsync(CarbonCalculation calculation, CancellationToken ct = default)
        => await _context.CarbonCalculations.AddAsync(calculation, ct);

    public async Task AddRangeAsync(IEnumerable<CarbonCalculation> calculations, CancellationToken ct = default)
        => await _context.CarbonCalculations.AddRangeAsync(calculations, ct);
}
