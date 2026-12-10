using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EcoVision.DAL.Context;

public class EcoVisionDbContext : DbContext
{
    public EcoVisionDbContext(DbContextOptions<EcoVisionDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<AuthToken> AuthTokens => Set<AuthToken>();
    public DbSet<EmissionFactor> EmissionFactors => Set<EmissionFactor>();
    public DbSet<MediaSubmission> MediaSubmissions => Set<MediaSubmission>();
    public DbSet<DetectedActivity> DetectedActivities => Set<DetectedActivity>();
    public DbSet<CarbonCalculation> CarbonCalculations => Set<CarbonCalculation>();
    public DbSet<DailyMeterReading> DailyMeterReadings => Set<DailyMeterReading>();
    public DbSet<MonthlyUtilityBill> MonthlyUtilityBills => Set<MonthlyUtilityBill>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Picks up every IEntityTypeConfiguration in this assembly automatically
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EcoVisionDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
