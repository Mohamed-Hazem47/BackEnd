using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class MonthlyUtilityBillConfiguration : IEntityTypeConfiguration<MonthlyUtilityBill>
{
    public void Configure(EntityTypeBuilder<MonthlyUtilityBill> b)
    {
        b.ToTable("MonthlyUtilityBills", tb =>
        {
            tb.HasCheckConstraint("CK_MonthlyUtilityBills_Month", "[BillingMonth]>=(1) AND [BillingMonth]<=(12)");
            tb.HasCheckConstraint("CK_MonthlyUtilityBills_Year", "[BillingYear]>=(2020) AND [BillingYear]<=(2100)");
            tb.HasCheckConstraint("CK_MonthlyUtilityBills_Total_kWh", "[Total_kWh]>=(0)");
            tb.HasCheckConstraint("CK_MonthlyUtilityBills_DailyAvg_kWh", "[DailyAvg_kWh]>=(0)");
            tb.HasCheckConstraint("CK_MonthlyUtilityBills_TotalCO2e", "[TotalCO2e_kg]>=(0)");
        });

        b.HasKey(x => x.BillId).HasName("PK_MonthlyUtilityBills");

        b.Property(x => x.BillId).HasColumnName("BillID").ValueGeneratedOnAdd();
        b.Property(x => x.FacilityZone).HasColumnName("FacilityZone").IsRequired().HasMaxLength(150);
        b.Property(x => x.BillingYear).HasColumnName("BillingYear");
        b.Property(x => x.BillingMonth).HasColumnName("BillingMonth");
        b.Property(x => x.TotalKwh).HasColumnName("Total_kWh").HasPrecision(18, 4);
        b.Property(x => x.DailyAvgKwh).HasColumnName("DailyAvg_kWh").HasPrecision(18, 4);
        b.Property(x => x.TotalCo2eKg).HasColumnName("TotalCO2e_kg").HasPrecision(18, 6);
        b.Property(x => x.ReceiptReference).HasColumnName("ReceiptReference").HasMaxLength(250);
        b.Property(x => x.EnteredByAdminId).HasColumnName("EnteredByAdminID");
        b.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => new { x.FacilityZone, x.BillingYear, x.BillingMonth })
            .IsUnique()
            .HasDatabaseName("UQ_MonthlyUtilityBills_Zone_Period");
        b.HasIndex(x => new { x.BillingYear, x.BillingMonth })
            .IsDescending(true, true)
            .HasDatabaseName("IX_MonthlyUtilityBills_Period");

        b.HasOne(x => x.EnteredByAdmin)
            .WithMany(u => u.EnteredUtilityBills)
            .HasForeignKey(x => x.EnteredByAdminId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_MonthlyUtilityBills_AdminUser");
    }
}
