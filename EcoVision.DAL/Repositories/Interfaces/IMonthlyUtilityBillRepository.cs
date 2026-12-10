using EcoVision.Models.Entities;

namespace EcoVision.DAL.Repositories.Interfaces;

public interface IMonthlyUtilityBillRepository
{
    Task<MonthlyUtilityBill?> GetByZoneAndPeriodAsync(string facilityZone, int billingYear, int billingMonth, CancellationToken ct = default);
    Task<IReadOnlyList<MonthlyUtilityBill>> GetByYearAsync(int billingYear, string? facilityZone = null, CancellationToken ct = default);
    Task AddAsync(MonthlyUtilityBill bill, CancellationToken ct = default);
}
