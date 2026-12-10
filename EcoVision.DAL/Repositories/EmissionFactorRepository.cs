using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class EmissionFactorRepository : IEmissionFactorRepository
{
    private readonly EcoVisionDbContext _context;

    public EmissionFactorRepository(EcoVisionDbContext context) => _context = context;

    public Task<EmissionFactor?> GetActiveFactorAsync(
        string category, string classCode, string region = "Egypt", CancellationToken ct = default)
        => _context.EmissionFactors
            .AsNoTracking()
            .Where(f => f.Category == category
                     && f.ClassCode == classCode
                     && f.Region == region
                     && f.IsActive)
            .OrderByDescending(f => f.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<EmissionFactor>> GetAllActiveAsync(
        string? category = null, CancellationToken ct = default)
    {
        var query = _context.EmissionFactors.AsNoTracking().Where(f => f.IsActive);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(f => f.Category == category);

        return await query
            .OrderBy(f => f.Category)
            .ThenBy(f => f.ClassCode)
            .ToListAsync(ct);
    }

    public async Task AddAsync(EmissionFactor factor, CancellationToken ct = default)
        => await _context.EmissionFactors.AddAsync(factor, ct);
}
