using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class DailyMeterReadingConfiguration : IEntityTypeConfiguration<DailyMeterReading>
{
    public void Configure(EntityTypeBuilder<DailyMeterReading> b)
    {
        b.ToTable("DailyMeterReadings", tb =>
        {
            tb.HasCheckConstraint("CK_DailyMeterReadings_MeterValue", "[MeterValue_kWh]>=(0)");
            tb.HasCheckConstraint("CK_DailyMeterReadings_Delta", "[Delta_kWh]>=(0)");
            tb.HasCheckConstraint("CK_DailyMeterReadings_CO2e", "[CO2e_kg]>=(0)");
        });

        b.HasKey(x => x.ReadingId).HasName("PK_DailyMeterReadings");

        b.Property(x => x.ReadingId).HasColumnName("ReadingID").ValueGeneratedOnAdd();
        b.Property(x => x.FacilityZone).HasColumnName("FacilityZone").IsRequired().HasMaxLength(150);
        b.Property(x => x.ReadingDate).HasColumnName("ReadingDate").HasColumnType("date");
        b.Property(x => x.MeterValueKwh).HasColumnName("MeterValue_kWh").HasPrecision(18, 4);
        b.Property(x => x.DeltaKwh).HasColumnName("Delta_kWh").HasPrecision(18, 4);
        b.Property(x => x.Co2eKg).HasColumnName("CO2e_kg").HasPrecision(18, 6);
        b.Property(x => x.RecordedByAdminId).HasColumnName("RecordedByAdminID");
        b.Property(x => x.CreatedAt).HasColumnName("CreatedAt").HasColumnType("datetime2").HasDefaultValueSql("(sysutcdatetime())");

        b.HasIndex(x => new { x.FacilityZone, x.ReadingDate })
            .IsUnique()
            .HasDatabaseName("UQ_DailyMeterReadings_Zone_Date");
        b.HasIndex(x => x.ReadingDate)
            .IsDescending()
            .HasDatabaseName("IX_DailyMeterReadings_ReadingDate");

        b.HasOne(x => x.RecordedByAdmin)
            .WithMany(u => u.RecordedMeterReadings)
            .HasForeignKey(x => x.RecordedByAdminId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_DailyMeterReadings_AdminUser");
    }
}
