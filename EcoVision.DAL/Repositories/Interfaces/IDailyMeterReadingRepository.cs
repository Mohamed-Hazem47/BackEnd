using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IDailyMeterReadingRepository
{
    Task<DailyMeterReading?> GetByZoneAndDateAsync(string facilityZone, DateOnly readingDate, CancellationToken ct = default);
    Task<IReadOnlyList<DailyMeterReading>> GetRangeAsync(DateOnly fromDate, DateOnly toDate, string? facilityZone = null, CancellationToken ct = default);
    Task AddAsync(DailyMeterReading reading, CancellationToken ct = default);
}
