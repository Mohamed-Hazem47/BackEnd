using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface ICarbonCalculationRepository
{
    Task<IReadOnlyList<CarbonCalculation>> GetByUserRangeAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<IReadOnlyDictionary<int, decimal>> GetInstitutionalSummaryByScopeAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task AddAsync(CarbonCalculation calculation, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<CarbonCalculation> calculations, CancellationToken ct = default);
}
