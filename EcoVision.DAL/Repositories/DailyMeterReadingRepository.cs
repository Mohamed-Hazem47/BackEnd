using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class DailyMeterReadingRepository : IDailyMeterReadingRepository
{
    private readonly EcoVisionDbContext _context;

    public DailyMeterReadingRepository(EcoVisionDbContext context) => _context = context;

    public Task<DailyMeterReading?> GetByZoneAndDateAsync(
        string facilityZone, DateOnly readingDate, CancellationToken ct = default)
        => _context.DailyMeterReadings
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.FacilityZone == facilityZone && r.ReadingDate == readingDate, ct);

    public async Task<IReadOnlyList<DailyMeterReading>> GetRangeAsync(
        DateOnly fromDate, DateOnly toDate, string? facilityZone = null, CancellationToken ct = default)
    {
        var query = _context.DailyMeterReadings
            .AsNoTracking()
            .Where(r => r.ReadingDate >= fromDate && r.ReadingDate <= toDate);

        if (!string.IsNullOrWhiteSpace(facilityZone))
            query = query.Where(r => r.FacilityZone == facilityZone);

        return await query
            .OrderByDescending(r => r.ReadingDate)
            .ThenBy(r => r.FacilityZone)
            .ToListAsync(ct);
    }

    public async Task AddAsync(DailyMeterReading reading, CancellationToken ct = default)
        => await _context.DailyMeterReadings.AddAsync(reading, ct);
}
