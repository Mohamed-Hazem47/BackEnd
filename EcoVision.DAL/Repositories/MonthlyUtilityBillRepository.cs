using EcoVision.DAL.Context;
using EcoVision.DAL.Repositories.Interfaces;
using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Repositories;

public class MonthlyUtilityBillRepository : IMonthlyUtilityBillRepository
{
    private readonly EcoVisionDbContext _context;

    public MonthlyUtilityBillRepository(EcoVisionDbContext context) => _context = context;

    public Task<MonthlyUtilityBill?> GetByZoneAndPeriodAsync(
        string facilityZone, int billingYear, int billingMonth, CancellationToken ct = default)
        => _context.MonthlyUtilityBills
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.FacilityZone == facilityZone
                  && b.BillingYear == billingYear
                  && b.BillingMonth == billingMonth,
                ct);

    public async Task<IReadOnlyList<MonthlyUtilityBill>> GetByYearAsync(
        int billingYear, string? facilityZone = null, CancellationToken ct = default)
    {
        var query = _context.MonthlyUtilityBills
            .AsNoTracking()
            .Where(b => b.BillingYear == billingYear);

        if (!string.IsNullOrWhiteSpace(facilityZone))
            query = query.Where(b => b.FacilityZone == facilityZone);

        return await query
            .OrderByDescending(b => b.BillingMonth)
            .ThenBy(b => b.FacilityZone)
            .ToListAsync(ct);
    }

    public async Task AddAsync(MonthlyUtilityBill bill, CancellationToken ct = default)
        => await _context.MonthlyUtilityBills.AddAsync(bill, ct);
}
