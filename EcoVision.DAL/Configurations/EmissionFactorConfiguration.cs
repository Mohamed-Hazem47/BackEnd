using EcoVision.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcoVision.DAL.Configurations;

public class EmissionFactorConfiguration : IEntityTypeConfiguration<EmissionFactor>
{
    public void Configure(EntityTypeBuilder<EmissionFactor> b)
    {
        b.ToTable("EmissionFactors", tb =>
        {
            tb.HasCheckConstraint(
                "CK_EmissionFactors_Category",
                "[Category]='Appliance' OR [Category]='Food' OR [Category]=N'Activity' OR [Category]=N'Grid'");
            tb.HasCheckConstraint("CK_EmissionFactors_FactorValue", "[FactorValue_kgCO2e]>=(0)");
        });

        b.HasKey(x => x.FactorId).HasName("PK_EmissionFactors");

        b.Property(x => x.FactorId).HasColumnName("FactorID").ValueGeneratedOnAdd();
        b.Property(x => x.Category).HasColumnName("Category").IsRequired().HasMaxLength(30);
        b.Property(x => x.ClassCode).HasColumnName("ClassCode").IsRequired().HasMaxLength(100);
        b.Property(x => x.Unit).HasColumnName("Unit").IsRequired().HasMaxLength(50);
        b.Property(x => x.FactorValueKgCo2e).HasColumnName("FactorValue_kgCO2e").HasPrecision(18, 6);
        b.Property(x => x.Region).HasColumnName("Region").IsRequired().HasMaxLength(100).HasDefaultValue("Egypt");
        b.Property(x => x.SourceDocument).HasColumnName("SourceDocument").HasMaxLength(250);
        b.Property(x => x.EffectiveFrom).HasColumnName("EffectiveFrom").HasColumnType("datetime2");
        b.Property(x => x.IsActive).HasColumnName("IsActive").HasDefaultValue(true);

        b.HasIndex(x => new { x.Category, x.ClassCode, x.IsActive, x.EffectiveFrom })
            .IsDescending(false, false, false, true)
            .HasDatabaseName("IX_EmissionFactors_Category_ClassCode_Active");

        b.HasIndex(x => new { x.Category, x.ClassCode, x.Region })
            .IsUnique()
            .HasFilter("[IsActive] = 1")
            .HasDatabaseName("UX_EmissionFactors_Active_Category_ClassCode_Region");
    }
}
