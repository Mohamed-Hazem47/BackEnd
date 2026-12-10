using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IEmissionFactorRepository
{
    Task<EmissionFactor?> GetActiveFactorAsync(string category, string classCode, string region = "Egypt", CancellationToken ct = default);
    Task<IReadOnlyList<EmissionFactor>> GetAllActiveAsync(string? category = null, CancellationToken ct = default);
    Task AddAsync(EmissionFactor factor, CancellationToken ct = default);
}
